using System;
using System.Collections.Generic;
using System.Linq;

namespace VirtoCommerce.Loyalty.Core.Models.Tiers;

/// <summary>
/// A set of measurable rules joined by <see cref="Operator"/> ("All" or "Any"), measured over <see cref="Period"/>.
/// An empty set is always satisfied.
/// </summary>
public class LoyaltyTierRuleSet : ICloneable
{
    public string Operator { get; set; } = ModuleConstants.LoyaltyTiers.RuleOperators.All;

    public LoyaltyTierPeriod Period { get; set; } = new();

    public IList<LoyaltyTierRule> Rules { get; set; } = [];

    public object Clone()
    {
        var result = (LoyaltyTierRuleSet)MemberwiseClone();
        result.Period = (LoyaltyTierPeriod)Period?.Clone();
        result.Rules = Rules?.Select(x => (LoyaltyTierRule)x.Clone()).ToList();
        return result;
    }
}

public class LoyaltyTierRule : ICloneable
{
    /// <summary>
    /// "OrderTotal", "OrderCount" or "PointsEarned".
    /// </summary>
    public string Metric { get; set; }

    /// <summary>
    /// Minimum value the metric must reach.
    /// </summary>
    public decimal Value { get; set; }

    public object Clone()
    {
        return MemberwiseClone();
    }
}

public class LoyaltyTierPeriod : ICloneable
{
    /// <summary>
    /// "RollingMonths", "CalendarYear" or "SinceAssigned".
    /// </summary>
    public string Type { get; set; } = ModuleConstants.LoyaltyTiers.PeriodTypes.RollingMonths;

    /// <summary>
    /// Window length for "RollingMonths".
    /// </summary>
    public int Months { get; set; } = 12;

    /// <summary>
    /// Start of the window that ends at <paramref name="now"/>.
    /// </summary>
    public DateTime GetStart(DateTime now, DateTime? assignedDate)
    {
        return Type switch
        {
            ModuleConstants.LoyaltyTiers.PeriodTypes.CalendarYear => new DateTime(now.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            ModuleConstants.LoyaltyTiers.PeriodTypes.SinceAssigned => assignedDate ?? now.AddMonths(-Math.Max(Months, 1)),
            _ => now.AddMonths(-Math.Max(Months, 1)),
        };
    }

    public object Clone()
    {
        return MemberwiseClone();
    }
}
