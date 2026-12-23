using VirtoCommerce.Platform.Core.Common;

namespace VirtoCommerce.Loyalty.Core.Models.Tiers;

public class LoyaltyTierSearchCriteria : SearchCriteriaBase
{
    public string StoreId { get; set; }

    public bool? IsActive { get; set; }

    public string Code { get; set; }
}

public class LoyaltyTierSearchResult : GenericSearchResult<LoyaltyTier>;

public class LoyaltyTierAssignmentSearchCriteria : SearchCriteriaBase
{
    public string StoreId { get; set; }

    public string HolderType { get; set; }

    public string[] HolderIds { get; set; }

    public string TierId { get; set; }

    public bool? IsLocked { get; set; }

    /// <summary>
    /// Only assignments whose review date or grace end is at or before this date.
    /// </summary>
    public System.DateTime? DueBefore { get; set; }
}

public class LoyaltyTierAssignmentSearchResult : GenericSearchResult<LoyaltyTierAssignment>;

public class LoyaltyTierHistorySearchCriteria : SearchCriteriaBase
{
    public string StoreId { get; set; }

    public string HolderType { get; set; }

    public string HolderId { get; set; }

    public string ChangeType { get; set; }
}

public class LoyaltyTierHistorySearchResult : GenericSearchResult<LoyaltyTierHistory>;
