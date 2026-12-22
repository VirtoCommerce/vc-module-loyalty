using System;
using System.Collections.Generic;

namespace VirtoCommerce.Loyalty.Core.Models.Tiers;

/// <summary>
/// A holder's tier standing, as shown on the storefront.
/// </summary>
public class LoyaltyTierStatus
{
    public string StoreId { get; set; }

    public string HolderType { get; set; }

    public string HolderId { get; set; }

    public LoyaltyTier CurrentTier { get; set; }

    public LoyaltyTier NextTier { get; set; }

    /// <summary>
    /// Progress towards <see cref="NextTier"/>'s entry rules.
    /// </summary>
    public IList<LoyaltyTierRuleProgress> NextTierProgress { get; set; } = [];

    /// <summary>
    /// Progress towards keeping <see cref="CurrentTier"/> at the review date.
    /// </summary>
    public IList<LoyaltyTierRuleProgress> RetentionProgress { get; set; } = [];

    public DateTime? AssignedDate { get; set; }

    public DateTime? ReviewDate { get; set; }

    public DateTime? GraceUntil { get; set; }

    public bool IsLocked { get; set; }

    /// <summary>
    /// The retention rules are not met today: the holder would lose the tier at the review date.
    /// </summary>
    public bool IsAtRisk { get; set; }

    public decimal PointsMultiplier { get; set; } = 1m;

    /// <summary>
    /// All active tiers of the store, lowest first.
    /// </summary>
    public IList<LoyaltyTier> Tiers { get; set; } = [];
}

public class LoyaltyTierRuleProgress
{
    public string Metric { get; set; }

    public decimal Current { get; set; }

    public decimal Target { get; set; }

    public decimal Remaining => Target > Current ? Target - Current : 0m;

    private const int FullPercent = 100;

    public int Percent => Target <= 0 ? FullPercent : (int)Math.Min(FullPercent, Math.Floor(Current * FullPercent / Target));

    public bool IsMet => Current >= Target;
}
