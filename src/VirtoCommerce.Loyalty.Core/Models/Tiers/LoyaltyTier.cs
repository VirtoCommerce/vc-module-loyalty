using System;
using VirtoCommerce.Platform.Core.Common;

namespace VirtoCommerce.Loyalty.Core.Models.Tiers;

/// <summary>
/// A loyalty tier of a store (for example Bronze, Silver, Gold). Tiers are ordered by <see cref="Level"/>:
/// 1 is the lowest. A holder (an organization or a customer, per the store's balance calculation mode)
/// holds at most one tier of a store at a time.
/// </summary>
public class LoyaltyTier : AuditableEntity, ICloneable
{
    public string StoreId { get; set; }

    /// <summary>
    /// Code unique within the store, e.g. "Gold".
    /// </summary>
    public string Code { get; set; }

    public string Name { get; set; }

    public LocalizedString LocalizedName { get; set; }

    public LocalizedString Description { get; set; }

    /// <summary>
    /// Order of the tier, 1 = lowest.
    /// </summary>
    public int Level { get; set; }

    /// <summary>
    /// Display colour, e.g. "#C9A227".
    /// </summary>
    public string Color { get; set; }

    public string IconUrl { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// The tier is assigned by hand only; evaluation never assigns it and never takes it away.
    /// </summary>
    public bool IsManualOnly { get; set; }

    /// <summary>
    /// Multiplies the loyalty points the holder earns while in this tier.
    /// </summary>
    public decimal PointsMultiplier { get; set; } = 1m;

    /// <summary>
    /// Customer group synced onto the holder while it is in this tier. Promotions, price lists and
    /// loyalty program conditions can target it. Defaults to "Loyalty-&lt;Code&gt;".
    /// </summary>
    public string MemberGroup { get; set; }

    /// <summary>
    /// What a holder must reach to enter (or be upgraded to) this tier.
    /// </summary>
    public LoyaltyTierRuleSet EntryRules { get; set; } = new();

    /// <summary>
    /// What a holder must keep doing to stay in this tier at the review date. Empty means the entry rules apply.
    /// </summary>
    public LoyaltyTierRuleSet RetentionRules { get; set; } = new();

    public string GetMemberGroup()
    {
        return !MemberGroup.IsNullOrEmpty() ? MemberGroup : $"{ModuleConstants.LoyaltyTiers.MemberGroupPrefix}{Code}";
    }

    public LoyaltyTierRuleSet GetRetentionRules()
    {
        return RetentionRules?.Rules?.Count > 0 ? RetentionRules : EntryRules;
    }

    public object Clone()
    {
        var result = (LoyaltyTier)MemberwiseClone();

        result.LocalizedName = LocalizedName?.CloneTyped();
        result.Description = Description?.CloneTyped();
        result.EntryRules = EntryRules?.CloneTyped();
        result.RetentionRules = RetentionRules?.CloneTyped();

        return result;
    }
}
