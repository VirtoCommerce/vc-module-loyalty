using System;

namespace VirtoCommerce.Loyalty.Core.Models.Tiers;

/// <summary>
/// What a holder achieved over a window.
/// </summary>
public class LoyaltyTierMetrics : ICloneable
{
    public DateTime PeriodStart { get; set; }

    public DateTime PeriodEnd { get; set; }

    public decimal OrderTotal { get; set; }

    public int OrderCount { get; set; }

    public decimal PointsEarned { get; set; }

    public decimal GetValue(string metric)
    {
        return metric switch
        {
            ModuleConstants.LoyaltyTiers.Metrics.OrderTotal => OrderTotal,
            ModuleConstants.LoyaltyTiers.Metrics.OrderCount => OrderCount,
            ModuleConstants.LoyaltyTiers.Metrics.PointsEarned => PointsEarned,
            _ => 0m,
        };
    }

    public object Clone()
    {
        return MemberwiseClone();
    }
}
