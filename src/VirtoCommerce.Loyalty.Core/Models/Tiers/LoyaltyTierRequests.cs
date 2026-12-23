namespace VirtoCommerce.Loyalty.Core.Models.Tiers;

/// <summary>
/// Assign a tier to a holder by hand.
/// </summary>
public class LoyaltyTierManualAssignRequest
{
    public string StoreId { get; set; }

    public string HolderType { get; set; }

    public string HolderId { get; set; }

    public string TierId { get; set; }

    public string Reason { get; set; }

    /// <summary>
    /// Also lock the assignment so evaluation leaves it alone.
    /// </summary>
    public bool Lock { get; set; }
}

public class LoyaltyTierLockRequest
{
    public string StoreId { get; set; }

    public string HolderType { get; set; }

    public string HolderId { get; set; }

    public bool IsLocked { get; set; }

    public string Reason { get; set; }
}

public class LoyaltyTierEvaluationRequest
{
    public string StoreId { get; set; }

    /// <summary>
    /// Holders to evaluate; empty means every candidate of the store.
    /// </summary>
    public string[] HolderIds { get; set; }

    /// <summary>
    /// "Scheduled" (default) or "Realtime".
    /// </summary>
    public string Mode { get; set; } = ModuleConstants.LoyaltyTiers.EvaluationModes.Scheduled;

    public bool DryRun { get; set; }
}
