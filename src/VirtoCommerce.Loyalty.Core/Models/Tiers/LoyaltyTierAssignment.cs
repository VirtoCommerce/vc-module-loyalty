using System;
using VirtoCommerce.Platform.Core.Common;

namespace VirtoCommerce.Loyalty.Core.Models.Tiers;

/// <summary>
/// The tier a holder currently holds in a store. One row per store and holder.
/// </summary>
public class LoyaltyTierAssignment : AuditableEntity, ICloneable
{
    public string StoreId { get; set; }

    /// <summary>
    /// "Organization" or "Customer".
    /// </summary>
    public string HolderType { get; set; }

    /// <summary>
    /// Organization id, or the customer's user id.
    /// </summary>
    public string HolderId { get; set; }

    /// <summary>
    /// Display name of the holder at the time of the last change (informational).
    /// </summary>
    public string HolderName { get; set; }

    public string TierId { get; set; }

    public DateTime AssignedDate { get; set; }

    /// <summary>
    /// When retention is next reviewed.
    /// </summary>
    public DateTime? ReviewDate { get; set; }

    /// <summary>
    /// Set when retention failed at the review date: the holder keeps the tier until this date.
    /// </summary>
    public DateTime? GraceUntil { get; set; }

    /// <summary>
    /// A locked assignment is skipped by evaluation.
    /// </summary>
    public bool IsLocked { get; set; }

    public string LockReason { get; set; }

    /// <summary>
    /// "Auto" or "Manual".
    /// </summary>
    public string Source { get; set; }

    public object Clone()
    {
        return MemberwiseClone();
    }
}
