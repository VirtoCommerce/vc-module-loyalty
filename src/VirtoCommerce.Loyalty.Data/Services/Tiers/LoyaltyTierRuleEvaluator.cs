using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VirtoCommerce.Loyalty.Core;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Platform.Core.Common;
using static VirtoCommerce.Loyalty.Core.ModuleConstants.LoyaltyTiers;

namespace VirtoCommerce.Loyalty.Data.Services.Tiers;

/// <summary>
/// Pure tier logic: rule checks, progress, and the decision what a holder's tier becomes. No I/O except
/// through the metrics callback, so the whole decision table is unit-testable.
/// </summary>
public static class LoyaltyTierRuleEvaluator
{
    public static bool IsSatisfied(LoyaltyTierRuleSet ruleSet, LoyaltyTierMetrics metrics)
    {
        if (ruleSet?.Rules == null)
        {
            return true;
        }

        var rules = ruleSet.Rules.Where(x => !x.Metric.IsNullOrEmpty()).ToList();
        if (rules.Count == 0)
        {
            return true;
        }

        var results = rules.Select(x => metrics.GetValue(x.Metric) >= x.Value);

        return ruleSet.Operator.EqualsIgnoreCase(RuleOperators.Any)
            ? results.Any(x => x)
            : results.All(x => x);
    }

    public static IList<LoyaltyTierRuleProgress> GetProgress(LoyaltyTierRuleSet ruleSet, LoyaltyTierMetrics metrics)
    {
        return ruleSet?.Rules?
            .Where(x => !x.Metric.IsNullOrEmpty())
            .Select(x => new LoyaltyTierRuleProgress
            {
                Metric = x.Metric,
                Current = metrics.GetValue(x.Metric),
                Target = x.Value,
            })
            .ToList() ?? [];
    }

    /// <summary>
    /// Decides the holder's next state.
    /// </summary>
    /// <param name="tiers">All tiers of the store (active and inactive).</param>
    /// <param name="assignment">The current assignment, or null.</param>
    /// <param name="getMetrics">Measures the holder over a rule set's period.</param>
    public static async Task<LoyaltyTierDecision> DecideAsync(
        IList<LoyaltyTier> tiers,
        LoyaltyTierAssignment assignment,
        Func<LoyaltyTierRuleSet, Task<LoyaltyTierMetrics>> getMetrics,
        string mode,
        DateTime now,
        int reviewPeriodMonths,
        int gracePeriodDays)
    {
        var decision = new LoyaltyTierDecision { FromTier = tiers.FirstOrDefault(x => x.Id == assignment?.TierId) };
        var current = decision.FromTier;

        var skipReason = GetSkipReason(assignment, current);
        if (skipReason != null)
        {
            decision.IsSkipped = true;
            decision.Reason = skipReason;
            return decision;
        }

        var autoTiers = tiers
            .Where(x => x.IsActive && !x.IsManualOnly)
            .OrderBy(x => x.Level)
            .ToList();

        var eligible = await FindEligibleTierAsync(autoTiers, getMetrics, decision);
        var nextReview = now.AddMonths(Math.Max(reviewPeriodMonths, 1));

        if (current == null)
        {
            if (eligible != null)
            {
                SetEntry(decision, eligible, ChangeTypes.Initial, nextReview);
            }

            return decision;
        }

        if (eligible != null && eligible.Level > current.Level)
        {
            SetEntry(decision, eligible, ChangeTypes.Upgrade, nextReview);
            return decision;
        }

        if (!IsReviewDue(assignment, mode, now))
        {
            return decision;
        }

        await DecideReviewAsync(decision, autoTiers, assignment, getMetrics, now, nextReview, gracePeriodDays);

        return decision;
    }

    private static string GetSkipReason(LoyaltyTierAssignment assignment, LoyaltyTier current)
    {
        if (assignment?.IsLocked == true)
        {
            return "The assignment is locked.";
        }

        return current?.IsManualOnly == true ? "The tier is assigned by hand only." : null;
    }

    /// <summary>
    /// The highest tier whose entry rules hold; its metrics go to the decision.
    /// </summary>
    private static async Task<LoyaltyTier> FindEligibleTierAsync(
        IList<LoyaltyTier> autoTiers,
        Func<LoyaltyTierRuleSet, Task<LoyaltyTierMetrics>> getMetrics,
        LoyaltyTierDecision decision)
    {
        foreach (var tier in autoTiers.AsEnumerable().Reverse())
        {
            var metrics = await getMetrics(tier.EntryRules);
            if (IsSatisfied(tier.EntryRules, metrics))
            {
                decision.Metrics = metrics;
                return tier;
            }
        }

        return null;
    }

    private static void SetEntry(LoyaltyTierDecision decision, LoyaltyTier tier, string changeType, DateTime nextReview)
    {
        decision.ToTier = tier;
        decision.ChangeType = changeType;
        decision.ReviewDate = nextReview;
        decision.Reason = $"Entry rules of '{tier.Code}' are met.";
    }

    private static bool IsReviewDue(LoyaltyTierAssignment assignment, string mode, DateTime now)
    {
        return mode.EqualsIgnoreCase(EvaluationModes.Scheduled) && assignment.ReviewDate != null && assignment.ReviewDate <= now;
    }

    /// <summary>
    /// Review date reached: the current tier is retained, enters its grace period, or drops one level.
    /// </summary>
    private static async Task DecideReviewAsync(
        LoyaltyTierDecision decision,
        IList<LoyaltyTier> autoTiers,
        LoyaltyTierAssignment assignment,
        Func<LoyaltyTierRuleSet, Task<LoyaltyTierMetrics>> getMetrics,
        DateTime now,
        DateTime nextReview,
        int gracePeriodDays)
    {
        var current = decision.FromTier;
        var retentionRules = current.GetRetentionRules();
        var retentionMetrics = await getMetrics(retentionRules);
        decision.Metrics = retentionMetrics;

        if (IsSatisfied(retentionRules, retentionMetrics))
        {
            decision.ToTier = current;
            decision.ChangeType = ChangeTypes.Retained;
            decision.ReviewDate = nextReview;
            decision.Reason = $"Retention rules of '{current.Code}' are met.";
            return;
        }

        if (gracePeriodDays > 0 && assignment.GraceUntil == null)
        {
            decision.ToTier = current;
            decision.ChangeType = ChangeTypes.GraceStarted;
            decision.ReviewDate = assignment.ReviewDate;
            decision.GraceUntil = now.AddDays(gracePeriodDays);
            decision.Reason = $"Retention rules of '{current.Code}' are not met; grace period until {decision.GraceUntil:yyyy-MM-dd}.";
            return;
        }

        if (assignment.GraceUntil != null && assignment.GraceUntil > now)
        {
            // Still in grace: nothing changes yet.
            return;
        }

        // Down by one level at most.
        decision.ToTier = autoTiers.LastOrDefault(x => x.Level < current.Level);
        decision.ChangeType = ChangeTypes.Downgrade;
        decision.ReviewDate = decision.ToTier != null ? nextReview : null;
        decision.Reason = $"Retention rules of '{current.Code}' are not met.";
    }
}

public class LoyaltyTierDecision
{
    public LoyaltyTier FromTier { get; set; }

    /// <summary>
    /// The tier after the change; null with a Downgrade means the holder loses its tier.
    /// </summary>
    public LoyaltyTier ToTier { get; set; }

    public string ChangeType { get; set; }

    public string Reason { get; set; }

    public DateTime? ReviewDate { get; set; }

    public DateTime? GraceUntil { get; set; }

    public LoyaltyTierMetrics Metrics { get; set; }

    public bool IsSkipped { get; set; }

    public bool HasChange => ChangeType != null;
}
