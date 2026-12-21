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

        if (assignment?.IsLocked == true)
        {
            decision.IsSkipped = true;
            decision.Reason = "The assignment is locked.";
            return decision;
        }

        if (current?.IsManualOnly == true)
        {
            decision.IsSkipped = true;
            decision.Reason = "The tier is assigned by hand only.";
            return decision;
        }

        var autoTiers = tiers
            .Where(x => x.IsActive && !x.IsManualOnly)
            .OrderBy(x => x.Level)
            .ToList();

        // The highest tier whose entry rules hold.
        LoyaltyTier eligible = null;
        foreach (var tier in autoTiers.AsEnumerable().Reverse())
        {
            var metrics = await getMetrics(tier.EntryRules);
            if (IsSatisfied(tier.EntryRules, metrics))
            {
                eligible = tier;
                decision.Metrics = metrics;
                break;
            }
        }

        var nextReview = now.AddMonths(Math.Max(reviewPeriodMonths, 1));

        if (current == null)
        {
            if (eligible != null)
            {
                decision.ToTier = eligible;
                decision.ChangeType = ChangeTypes.Initial;
                decision.ReviewDate = nextReview;
                decision.Reason = $"Entry rules of '{eligible.Code}' are met.";
            }

            return decision;
        }

        if (eligible != null && eligible.Level > current.Level)
        {
            decision.ToTier = eligible;
            decision.ChangeType = ChangeTypes.Upgrade;
            decision.ReviewDate = nextReview;
            decision.Reason = $"Entry rules of '{eligible.Code}' are met.";
            return decision;
        }

        if (!mode.EqualsIgnoreCase(EvaluationModes.Scheduled) || assignment.ReviewDate == null || assignment.ReviewDate > now)
        {
            return decision;
        }

        // Review date reached: check retention of the current tier.
        var retentionRules = current.GetRetentionRules();
        var retentionMetrics = await getMetrics(retentionRules);
        decision.Metrics = retentionMetrics;

        if (IsSatisfied(retentionRules, retentionMetrics))
        {
            decision.ToTier = current;
            decision.ChangeType = ChangeTypes.Retained;
            decision.ReviewDate = nextReview;
            decision.Reason = $"Retention rules of '{current.Code}' are met.";
            return decision;
        }

        if (gracePeriodDays > 0 && assignment.GraceUntil == null)
        {
            decision.ToTier = current;
            decision.ChangeType = ChangeTypes.GraceStarted;
            decision.ReviewDate = assignment.ReviewDate;
            decision.GraceUntil = now.AddDays(gracePeriodDays);
            decision.Reason = $"Retention rules of '{current.Code}' are not met; grace period until {decision.GraceUntil:yyyy-MM-dd}.";
            return decision;
        }

        if (assignment.GraceUntil != null && assignment.GraceUntil > now)
        {
            // Still in grace: nothing changes yet.
            return decision;
        }

        // Down by one level at most.
        decision.ToTier = autoTiers.LastOrDefault(x => x.Level < current.Level);
        decision.ChangeType = ChangeTypes.Downgrade;
        decision.ReviewDate = decision.ToTier != null ? nextReview : null;
        decision.Reason = $"Retention rules of '{current.Code}' are not met.";

        return decision;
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
