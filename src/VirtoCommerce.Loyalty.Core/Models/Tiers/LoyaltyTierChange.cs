namespace VirtoCommerce.Loyalty.Core.Models.Tiers;

/// <summary>
/// The outcome of evaluating one holder: what changed, or would change in a dry run.
/// </summary>
public class LoyaltyTierChange
{
    public LoyaltyTierHolder Holder { get; set; }

    public string FromTierId { get; set; }

    public string FromTierCode { get; set; }

    public string ToTierId { get; set; }

    public string ToTierCode { get; set; }

    /// <summary>
    /// One of <see cref="ModuleConstants.LoyaltyTiers.ChangeTypes"/>; null when nothing changed.
    /// </summary>
    public string ChangeType { get; set; }

    public string Reason { get; set; }

    public LoyaltyTierMetrics Metrics { get; set; }

    public bool IsDryRun { get; set; }

    public bool IsSkipped { get; set; }

    public bool HasChange => ChangeType != null;
}
