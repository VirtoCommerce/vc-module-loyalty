using System;
using VirtoCommerce.Platform.Core.Common;

namespace VirtoCommerce.Loyalty.Core.Models.Tiers;

/// <summary>
/// An append-only record of a change to a holder's tier.
/// </summary>
public class LoyaltyTierHistory : AuditableEntity, ICloneable
{
    public string StoreId { get; set; }

    public string HolderType { get; set; }

    public string HolderId { get; set; }

    public string FromTierId { get; set; }

    public string ToTierId { get; set; }

    /// <summary>
    /// "Initial", "Upgrade", "Downgrade", "Retained", "GraceStarted", "Manual", "Locked" or "Unlocked".
    /// </summary>
    public string ChangeType { get; set; }

    public string Reason { get; set; }

    /// <summary>
    /// Metrics measured at the time of the change.
    /// </summary>
    public LoyaltyTierMetrics Metrics { get; set; }

    public object Clone()
    {
        var result = (LoyaltyTierHistory)MemberwiseClone();
        result.Metrics = (LoyaltyTierMetrics)Metrics?.Clone();
        return result;
    }
}
