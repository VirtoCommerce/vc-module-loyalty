using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Loyalty.Data.Services.Tiers;
using Xunit;
using static VirtoCommerce.Loyalty.Core.ModuleConstants.LoyaltyTiers;

namespace VirtoCommerce.Loyalty.Tests;

[Trait("Category", "Unit")]
public class LoyaltyTierRuleEvaluatorTests
{
    private static readonly DateTime Now = new(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc);

    private static readonly LoyaltyTier Bronze = Tier("bronze", 1, 0m);
    private static readonly LoyaltyTier Silver = Tier("silver", 2, 1000m);
    private static readonly LoyaltyTier Gold = Tier("gold", 3, 5000m);
    private static readonly LoyaltyTier Diamond = Tier("diamond", 4, 0m, isManualOnly: true);

    private static readonly IList<LoyaltyTier> Tiers = [Bronze, Silver, Gold, Diamond];

    [Theory]
    [InlineData(RuleOperators.All, 600, 4, false)]
    [InlineData(RuleOperators.All, 600, 6, false)]
    [InlineData(RuleOperators.All, 1200, 6, true)]
    [InlineData(RuleOperators.Any, 600, 6, true)]
    [InlineData(RuleOperators.Any, 600, 4, false)]
    public void IsSatisfied_CombinesRulesByOperator(string ruleOperator, decimal orderTotal, int orderCount, bool expected)
    {
        var ruleSet = new LoyaltyTierRuleSet
        {
            Operator = ruleOperator,
            Rules =
            [
                new LoyaltyTierRule { Metric = Metrics.OrderTotal, Value = 1000m },
                new LoyaltyTierRule { Metric = Metrics.OrderCount, Value = 5 },
            ],
        };

        Assert.Equal(expected, LoyaltyTierRuleEvaluator.IsSatisfied(ruleSet, new LoyaltyTierMetrics { OrderTotal = orderTotal, OrderCount = orderCount }));
    }

    [Fact]
    public void IsSatisfied_EmptyRuleSet_IsTrue()
    {
        Assert.True(LoyaltyTierRuleEvaluator.IsSatisfied(new LoyaltyTierRuleSet(), new LoyaltyTierMetrics()));
    }

    [Fact]
    public void GetProgress_ReportsPercentAndRemaining()
    {
        var progress = LoyaltyTierRuleEvaluator.GetProgress(Gold.EntryRules, new LoyaltyTierMetrics { OrderTotal = 1250m });

        var rule = Assert.Single(progress);
        Assert.Equal(25, rule.Percent);
        Assert.Equal(3750m, rule.Remaining);
        Assert.False(rule.IsMet);
    }

    [Fact]
    public async Task Decide_NoAssignment_AssignsHighestEligibleTier()
    {
        var decision = await Decide(assignment: null, orderTotal: 1500m, Modes.Realtime);

        Assert.Equal(ChangeTypes.Initial, decision.ChangeType);
        Assert.Same(Silver, decision.ToTier);
        Assert.Equal(Now.AddMonths(12), decision.ReviewDate);
    }

    [Fact]
    public async Task Decide_NeverAssignsManualOnlyTier()
    {
        var decision = await Decide(assignment: null, orderTotal: 1_000_000m, Modes.Scheduled);

        Assert.Same(Gold, decision.ToTier);
    }

    [Fact]
    public async Task Decide_Realtime_UpgradesWhenHigherTierReached()
    {
        var decision = await Decide(Assignment(Silver), orderTotal: 6000m, Modes.Realtime);

        Assert.Equal(ChangeTypes.Upgrade, decision.ChangeType);
        Assert.Same(Gold, decision.ToTier);
    }

    [Fact]
    public async Task Decide_Realtime_NeverDowngrades()
    {
        var decision = await Decide(Assignment(Gold, reviewDate: Now.AddDays(-1)), orderTotal: 0m, Modes.Realtime);

        Assert.False(decision.HasChange);
    }

    [Fact]
    public async Task Decide_Scheduled_BeforeReviewDate_KeepsTier()
    {
        var decision = await Decide(Assignment(Gold, reviewDate: Now.AddDays(1)), orderTotal: 0m, Modes.Scheduled);

        Assert.False(decision.HasChange);
    }

    [Fact]
    public async Task Decide_Scheduled_RetentionMet_ExtendsReview()
    {
        var decision = await Decide(Assignment(Gold, reviewDate: Now), orderTotal: 5000m, Modes.Scheduled);

        Assert.Equal(ChangeTypes.Retained, decision.ChangeType);
        Assert.Same(Gold, decision.ToTier);
        Assert.Equal(Now.AddMonths(12), decision.ReviewDate);
    }

    [Fact]
    public async Task Decide_Scheduled_RetentionFailed_StartsGrace()
    {
        var decision = await Decide(Assignment(Gold, reviewDate: Now), orderTotal: 0m, Modes.Scheduled, gracePeriodDays: 30);

        Assert.Equal(ChangeTypes.GraceStarted, decision.ChangeType);
        Assert.Same(Gold, decision.ToTier);
        Assert.Equal(Now.AddDays(30), decision.GraceUntil);
    }

    [Fact]
    public async Task Decide_Scheduled_InGrace_KeepsTier()
    {
        var decision = await Decide(Assignment(Gold, reviewDate: Now.AddDays(-5), graceUntil: Now.AddDays(25)), orderTotal: 0m, Modes.Scheduled, gracePeriodDays: 30);

        Assert.False(decision.HasChange);
    }

    [Fact]
    public async Task Decide_Scheduled_GraceOver_DowngradesOneLevelOnly()
    {
        // Metrics would qualify for nothing above Bronze, yet the holder drops one level, to Silver.
        var decision = await Decide(Assignment(Gold, reviewDate: Now.AddDays(-30), graceUntil: Now.AddDays(-1)), orderTotal: 0m, Modes.Scheduled, gracePeriodDays: 30);

        Assert.Equal(ChangeTypes.Downgrade, decision.ChangeType);
        Assert.Same(Silver, decision.ToTier);
    }

    [Fact]
    public async Task Decide_Scheduled_NoGrace_DowngradesAtReviewDate()
    {
        var decision = await Decide(Assignment(Silver, reviewDate: Now), orderTotal: 0m, Modes.Scheduled, gracePeriodDays: 0);

        Assert.Equal(ChangeTypes.Downgrade, decision.ChangeType);
        Assert.Same(Bronze, decision.ToTier);
    }

    [Fact]
    public async Task Decide_LockedAssignment_IsSkipped()
    {
        var assignment = Assignment(Silver, reviewDate: Now);
        assignment.IsLocked = true;

        var decision = await Decide(assignment, orderTotal: 1_000_000m, Modes.Scheduled);

        Assert.True(decision.IsSkipped);
        Assert.False(decision.HasChange);
    }

    [Fact]
    public async Task Decide_ManualOnlyTier_IsLeftAlone()
    {
        var decision = await Decide(Assignment(Diamond, reviewDate: Now.AddDays(-1)), orderTotal: 0m, Modes.Scheduled);

        Assert.True(decision.IsSkipped);
        Assert.False(decision.HasChange);
    }

    private static class Modes
    {
        public const string Realtime = EvaluationModes.Realtime;
        public const string Scheduled = EvaluationModes.Scheduled;
    }

    private static Task<LoyaltyTierDecision> Decide(LoyaltyTierAssignment assignment, decimal orderTotal, string mode, int gracePeriodDays = 0)
    {
        return LoyaltyTierRuleEvaluator.DecideAsync(
            Tiers,
            assignment,
            _ => Task.FromResult(new LoyaltyTierMetrics { OrderTotal = orderTotal }),
            mode,
            Now,
            reviewPeriodMonths: 12,
            gracePeriodDays);
    }

    private static LoyaltyTierAssignment Assignment(LoyaltyTier tier, DateTime? reviewDate = null, DateTime? graceUntil = null)
    {
        return new LoyaltyTierAssignment
        {
            Id = "a1",
            StoreId = "store",
            HolderType = HolderTypes.Organization,
            HolderId = "org1",
            TierId = tier.Id,
            AssignedDate = Now.AddMonths(-12),
            ReviewDate = reviewDate,
            GraceUntil = graceUntil,
        };
    }

    private static LoyaltyTier Tier(string code, int level, decimal orderTotal, bool isManualOnly = false)
    {
        return new LoyaltyTier
        {
            Id = code,
            StoreId = "store",
            Code = code,
            Name = code,
            Level = level,
            IsActive = true,
            IsManualOnly = isManualOnly,
            EntryRules = new LoyaltyTierRuleSet
            {
                Rules = orderTotal > 0 ? [new LoyaltyTierRule { Metric = Metrics.OrderTotal, Value = orderTotal }] : [],
            },
        };
    }
}
