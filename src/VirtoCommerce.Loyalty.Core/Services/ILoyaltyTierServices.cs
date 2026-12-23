using System.Collections.Generic;
using System.Threading.Tasks;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Platform.Core.GenericCrud;

namespace VirtoCommerce.Loyalty.Core.Services;

public interface ILoyaltyTierService : ICrudService<LoyaltyTier>;

public interface ILoyaltyTierSearchService : ISearchService<LoyaltyTierSearchCriteria, LoyaltyTierSearchResult, LoyaltyTier>;

public interface ILoyaltyTierAssignmentService : ICrudService<LoyaltyTierAssignment>;

public interface ILoyaltyTierAssignmentSearchService : ISearchService<LoyaltyTierAssignmentSearchCriteria, LoyaltyTierAssignmentSearchResult, LoyaltyTierAssignment>;

public interface ILoyaltyTierHistoryService : ICrudService<LoyaltyTierHistory>;

public interface ILoyaltyTierHistorySearchService : ISearchService<LoyaltyTierHistorySearchCriteria, LoyaltyTierHistorySearchResult, LoyaltyTierHistory>;

/// <summary>
/// Measures what a holder achieved over a window: orders, order total, points earned.
/// </summary>
public interface ILoyaltyTierMetricsService
{
    Task<LoyaltyTierMetrics> GetMetricsAsync(LoyaltyTierHolder holder, System.DateTime start, System.DateTime end);
}

/// <summary>
/// Measures what the tier prices saved a holder over a window.
/// </summary>
public interface ILoyaltyTierSavingsService
{
    /// <summary>
    /// The difference between the list price and the price list's price on the holder's order lines, promotions excluded.
    /// Counts orders placed in <paramref name="currencyCode"/> only.
    /// </summary>
    Task<decimal> GetSavingsAsync(LoyaltyTierHolder holder, System.DateTime start, System.DateTime end, string currencyCode);
}

/// <summary>
/// Evaluates, assigns and reports loyalty tiers.
/// </summary>
public interface ILoyaltyTierEvaluationService
{
    /// <summary>
    /// Resolves the tier holder for a user in a store: the organization when the store calculates loyalty
    /// per organization (and an organization is known), otherwise the customer. Null when tiers are off.
    /// </summary>
    Task<LoyaltyTierHolder> ResolveHolderAsync(string storeId, string userId, string organizationId);

    /// <summary>
    /// Evaluates one holder. Realtime mode only upgrades; Scheduled mode also reviews retention.
    /// </summary>
    Task<LoyaltyTierChange> EvaluateAsync(LoyaltyTierHolder holder, string mode, bool dryRun);

    /// <summary>
    /// Evaluates the holders of a store (all candidates when none are given).
    /// </summary>
    Task<IList<LoyaltyTierChange>> EvaluateStoreAsync(LoyaltyTierEvaluationRequest request);

    /// <summary>
    /// Evaluates every store that has tiers enabled, in Scheduled mode.
    /// </summary>
    Task<IList<LoyaltyTierChange>> EvaluateAllStoresAsync();

    Task<LoyaltyTierAssignment> AssignManuallyAsync(LoyaltyTierManualAssignRequest request);

    Task<LoyaltyTierAssignment> SetLockAsync(LoyaltyTierLockRequest request);

    Task<LoyaltyTierStatus> GetStatusAsync(LoyaltyTierHolder holder);

    /// <summary>
    /// Points multiplier of the holder's current tier; 1 when the holder has no tier or tiers are off.
    /// </summary>
    Task<decimal> GetPointsMultiplierAsync(string storeId, string userId, string organizationId);
}
