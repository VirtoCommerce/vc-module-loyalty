namespace VirtoCommerce.Loyalty.Core.Models.Tiers;

/// <summary>
/// Who holds a tier in a store: an organization or a customer (user id).
/// </summary>
public class LoyaltyTierHolder
{
    public string StoreId { get; set; }

    public string HolderType { get; set; }

    public string HolderId { get; set; }

    public bool IsOrganization => HolderType == ModuleConstants.LoyaltyTiers.HolderTypes.Organization;

    public string LockKey => $"loyalty-tier:{StoreId}:{HolderType}:{HolderId}";

    public override string ToString()
    {
        return $"{StoreId}/{HolderType}/{HolderId}";
    }
}
