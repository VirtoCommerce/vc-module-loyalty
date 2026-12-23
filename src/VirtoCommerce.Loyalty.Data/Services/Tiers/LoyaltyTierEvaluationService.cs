using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using VirtoCommerce.CustomerModule.Core.Model;
using VirtoCommerce.CustomerModule.Core.Services;
using VirtoCommerce.Loyalty.Core.Extensions;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Loyalty.Core.Services;
using VirtoCommerce.OrdersModule.Core.Model;
using VirtoCommerce.OrdersModule.Core.Model.Search;
using VirtoCommerce.OrdersModule.Core.Services;
using VirtoCommerce.Platform.Core.Common;
using VirtoCommerce.Platform.Core.DistributedLock;
using VirtoCommerce.Platform.Core.Settings;
using VirtoCommerce.StoreModule.Core.Model;
using VirtoCommerce.StoreModule.Core.Model.Search;
using VirtoCommerce.StoreModule.Core.Services;
using static VirtoCommerce.Loyalty.Core.ModuleConstants;

namespace VirtoCommerce.Loyalty.Data.Services.Tiers;

public class LoyaltyTierEvaluationService(
    ILoyaltyTierSearchService tierSearchService,
    ILoyaltyTierService tierService,
    ILoyaltyTierAssignmentService assignmentService,
    ILoyaltyTierAssignmentSearchService assignmentSearchService,
    ILoyaltyTierHistoryService historyService,
    ILoyaltyTierMetricsService metricsService,
    IStoreService storeService,
    IStoreSearchService storeSearchService,
    IMemberService memberService,
    IMemberResolver memberResolver,
    ICustomerOrderSearchService customerOrderSearchService,
    IDistributedLockService distributedLockService,
    ILogger<LoyaltyTierEvaluationService> logger)
    : ILoyaltyTierEvaluationService
{
    private const int DefaultLookbackMonths = 12;
    private const int LockTimeoutSeconds = 60;
    private const int TryLockTimeoutSeconds = 30;
    private const int LockRetryMilliseconds = 200;

    public virtual async Task<LoyaltyTierHolder> ResolveHolderAsync(string storeId, string userId, string organizationId)
    {
        if (storeId.IsNullOrEmpty())
        {
            return null;
        }

        var store = await storeService.GetNoCloneAsync(storeId);
        if (store == null || !IsTiersEnabled(store))
        {
            return null;
        }

        if (store.IsOrganizationBalanceCalculationMode())
        {
            organizationId = await ResolveOrganizationIdAsync(userId, organizationId);
            if (!organizationId.IsNullOrEmpty())
            {
                return CreateHolder(storeId, LoyaltyTiers.HolderTypes.Organization, organizationId);
            }
        }

        return userId.IsNullOrEmpty() ? null : CreateHolder(storeId, LoyaltyTiers.HolderTypes.Customer, userId);
    }

    /// <summary>
    /// The given organization, or else the first organization of the user.
    /// </summary>
    protected virtual async Task<string> ResolveOrganizationIdAsync(string userId, string organizationId)
    {
        if (!organizationId.IsNullOrEmpty() || userId.IsNullOrEmpty())
        {
            return organizationId;
        }

        return (await memberResolver.ResolveMemberByIdAsync(userId) as IHasOrganizations)?.Organizations?.FirstOrDefault();
    }

    public virtual Task<LoyaltyTierChange> EvaluateAsync(LoyaltyTierHolder holder, string mode, bool dryRun)
    {
        if (dryRun)
        {
            return EvaluateInternalAsync(holder, mode, dryRun: true);
        }

        return distributedLockService.ExecuteAsync(holder.LockKey,
            () => EvaluateInternalAsync(holder, mode, dryRun: false),
            lockTimeout: TimeSpan.FromSeconds(LockTimeoutSeconds),
            tryLockTimeout: TimeSpan.FromSeconds(TryLockTimeoutSeconds),
            retryInterval: TimeSpan.FromMilliseconds(LockRetryMilliseconds));
    }

    public virtual async Task<IList<LoyaltyTierChange>> EvaluateStoreAsync(LoyaltyTierEvaluationRequest request)
    {
        var result = new List<LoyaltyTierChange>();

        var store = await storeService.GetNoCloneAsync(request.StoreId);
        if (store == null || !IsTiersEnabled(store))
        {
            return result;
        }

        var holderType = store.IsOrganizationBalanceCalculationMode()
            ? LoyaltyTiers.HolderTypes.Organization
            : LoyaltyTiers.HolderTypes.Customer;

        var holderIds = !request.HolderIds.IsNullOrEmpty()
            ? request.HolderIds.Distinct().ToList()
            : await GetCandidateHolderIdsAsync(store, holderType);

        foreach (var holderId in holderIds)
        {
            try
            {
                var change = await EvaluateAsync(CreateHolder(store.Id, holderType, holderId), request.Mode ?? LoyaltyTiers.EvaluationModes.Scheduled, request.DryRun);
                result.Add(change);
            }
            catch (Exception ex)
            {
                // One failing holder must not stop the run for the others.
                logger.LogError(ex, "Loyalty tier evaluation failed for {StoreId}/{HolderId}", store.Id, holderId);
            }
        }

        return result;
    }

    public virtual async Task<IList<LoyaltyTierChange>> EvaluateAllStoresAsync()
    {
        var result = new List<LoyaltyTierChange>();

        var criteria = AbstractTypeFactory<StoreSearchCriteria>.TryCreateInstance();
        criteria.Take = LoyaltyTiers.PageSize;

        await foreach (var page in storeSearchService.SearchBatchesNoCloneAsync(criteria))
        {
            foreach (var store in page.Results.Where(IsTiersEnabled))
            {
                result.AddRange(await EvaluateStoreAsync(new LoyaltyTierEvaluationRequest
                {
                    StoreId = store.Id,
                    Mode = LoyaltyTiers.EvaluationModes.Scheduled,
                }));
            }
        }

        return result;
    }

    public virtual async Task<LoyaltyTierAssignment> AssignManuallyAsync(LoyaltyTierManualAssignRequest request)
    {
        var holder = CreateHolder(request.StoreId, request.HolderType, request.HolderId);

        var tier = await tierService.GetNoCloneAsync(request.TierId);
        if (tier == null || tier.StoreId != request.StoreId)
        {
            throw new InvalidOperationException($"Tier '{request.TierId}' does not belong to store '{request.StoreId}'.");
        }

        return await distributedLockService.ExecuteAsync(holder.LockKey, async () =>
        {
            var store = await storeService.GetNoCloneAsync(request.StoreId);
            var tiers = await GetTiersAsync(request.StoreId);
            var assignment = await GetAssignmentAsync(holder);
            var fromTierId = assignment?.TierId;
            var now = DateTime.UtcNow;

            assignment ??= NewAssignment(holder);
            assignment.HolderName = await GetHolderNameAsync(holder);
            assignment.TierId = tier.Id;
            assignment.Source = LoyaltyTiers.Sources.Manual;
            assignment.AssignedDate = now;
            assignment.ReviewDate = now.AddMonths(GetReviewPeriodMonths(store));
            assignment.GraceUntil = null;

            if (request.Lock)
            {
                assignment.IsLocked = true;
                assignment.LockReason = request.Reason;
            }

            await assignmentService.SaveChangesAsync([assignment]);
            await AddHistoryAsync(holder, fromTierId, tier.Id, LoyaltyTiers.ChangeTypes.Manual, request.Reason, metrics: null);
            await SyncMemberGroupsAsync(holder, tiers, tier);

            return assignment;
        },
        lockTimeout: TimeSpan.FromSeconds(LockTimeoutSeconds),
        tryLockTimeout: TimeSpan.FromSeconds(TryLockTimeoutSeconds),
        retryInterval: TimeSpan.FromMilliseconds(LockRetryMilliseconds));
    }

    public virtual async Task<LoyaltyTierAssignment> SetLockAsync(LoyaltyTierLockRequest request)
    {
        var holder = CreateHolder(request.StoreId, request.HolderType, request.HolderId);

        var assignment = await GetAssignmentAsync(holder)
            ?? throw new InvalidOperationException($"Holder '{holder}' has no tier to lock.");

        assignment.IsLocked = request.IsLocked;
        assignment.LockReason = request.IsLocked ? request.Reason : null;

        await assignmentService.SaveChangesAsync([assignment]);
        await AddHistoryAsync(holder, assignment.TierId, assignment.TierId,
            request.IsLocked ? LoyaltyTiers.ChangeTypes.Locked : LoyaltyTiers.ChangeTypes.Unlocked,
            request.Reason, metrics: null);

        return assignment;
    }

    public virtual async Task<LoyaltyTierStatus> GetStatusAsync(LoyaltyTierHolder holder)
    {
        var tiers = await GetTiersAsync(holder.StoreId);
        var assignment = await GetAssignmentAsync(holder);
        var current = tiers.FirstOrDefault(x => x.Id == assignment?.TierId);

        var status = CreateStatus(holder, tiers, assignment, current);

        if (status.NextTier != null)
        {
            var metrics = await GetMetricsAsync(holder, status.NextTier.EntryRules, assignment);
            status.NextTierProgress = LoyaltyTierRuleEvaluator.GetProgress(status.NextTier.EntryRules, metrics);
        }

        if (current != null && !current.IsManualOnly)
        {
            await SetRetentionAsync(status, holder, assignment, current);
        }

        return status;
    }

    protected static LoyaltyTierStatus CreateStatus(LoyaltyTierHolder holder, IList<LoyaltyTier> tiers, LoyaltyTierAssignment assignment, LoyaltyTier current)
    {
        var activeTiers = tiers.Where(x => x.IsActive).OrderBy(x => x.Level).ToList();
        var currentLevel = current?.Level ?? int.MinValue;

        return new LoyaltyTierStatus
        {
            StoreId = holder.StoreId,
            HolderType = holder.HolderType,
            HolderId = holder.HolderId,
            CurrentTier = current,
            AssignedDate = assignment?.AssignedDate,
            ReviewDate = assignment?.ReviewDate,
            GraceUntil = assignment?.GraceUntil,
            IsLocked = assignment?.IsLocked == true,
            PointsMultiplier = current?.PointsMultiplier > 0 ? current.PointsMultiplier : 1m,
            Tiers = activeTiers,
            NextTier = activeTiers.FirstOrDefault(x => !x.IsManualOnly && x.Level > currentLevel),
        };
    }

    /// <summary>
    /// Progress on the current tier's retention rules, and whether the tier would be lost at the review today.
    /// </summary>
    protected virtual async Task SetRetentionAsync(LoyaltyTierStatus status, LoyaltyTierHolder holder, LoyaltyTierAssignment assignment, LoyaltyTier current)
    {
        var retentionRules = current.GetRetentionRules();
        var metrics = await GetMetricsAsync(holder, retentionRules, assignment);
        status.RetentionProgress = LoyaltyTierRuleEvaluator.GetProgress(retentionRules, metrics);
        // a locked or manual-only tier is never reviewed, so it cannot be lost
        status.IsAtRisk = !status.IsLocked && !current.IsManualOnly && !LoyaltyTierRuleEvaluator.IsSatisfied(retentionRules, metrics);
    }

    public virtual async Task<decimal> GetPointsMultiplierAsync(string storeId, string userId, string organizationId)
    {
        var holder = await ResolveHolderAsync(storeId, userId, organizationId);
        if (holder == null)
        {
            return 1m;
        }

        var assignment = await GetAssignmentAsync(holder);
        if (assignment == null)
        {
            return 1m;
        }

        var tier = await tierService.GetNoCloneAsync(assignment.TierId);

        return tier is { IsActive: true, PointsMultiplier: > 0 } ? tier.PointsMultiplier : 1m;
    }

    protected virtual async Task<LoyaltyTierChange> EvaluateInternalAsync(LoyaltyTierHolder holder, string mode, bool dryRun)
    {
        var store = await storeService.GetNoCloneAsync(holder.StoreId);
        var tiers = await GetTiersAsync(holder.StoreId);
        var assignment = await GetAssignmentAsync(holder);
        var now = DateTime.UtcNow;

        var metricsCache = new Dictionary<DateTime, LoyaltyTierMetrics>();

        async Task<LoyaltyTierMetrics> GetMetrics(LoyaltyTierRuleSet ruleSet)
        {
            var start = (ruleSet?.Period ?? new LoyaltyTierPeriod()).GetStart(now, assignment?.AssignedDate);
            if (!metricsCache.TryGetValue(start, out var metrics))
            {
                metrics = await metricsService.GetMetricsAsync(holder, start, now);
                metricsCache[start] = metrics;
            }

            return metrics;
        }

        var decision = await LoyaltyTierRuleEvaluator.DecideAsync(tiers, assignment, GetMetrics, mode, now,
            GetReviewPeriodMonths(store), GetGracePeriodDays(store));

        var change = CreateChange(holder, decision, dryRun);

        if (dryRun || !decision.HasChange)
        {
            return change;
        }

        await SaveAssignmentAsync(holder, assignment, decision, now);

        await AddHistoryAsync(holder, decision.FromTier?.Id, decision.ToTier?.Id, decision.ChangeType, decision.Reason, decision.Metrics);

        if (decision.FromTier?.Id != decision.ToTier?.Id)
        {
            await SyncMemberGroupsAsync(holder, tiers, decision.ToTier);
        }

        return change;
    }

    protected static LoyaltyTierChange CreateChange(LoyaltyTierHolder holder, LoyaltyTierDecision decision, bool dryRun)
    {
        return new LoyaltyTierChange
        {
            Holder = holder,
            FromTierId = decision.FromTier?.Id,
            FromTierCode = decision.FromTier?.Code,
            ToTierId = decision.ToTier?.Id,
            ToTierCode = decision.ToTier?.Code,
            ChangeType = decision.ChangeType,
            Reason = decision.Reason,
            Metrics = decision.Metrics,
            IsDryRun = dryRun,
            IsSkipped = decision.IsSkipped,
        };
    }

    /// <summary>
    /// Writes the decided tier to the holder's assignment, or removes the assignment when the holder lost its tier.
    /// </summary>
    protected virtual async Task SaveAssignmentAsync(LoyaltyTierHolder holder, LoyaltyTierAssignment assignment, LoyaltyTierDecision decision, DateTime now)
    {
        if (decision.ToTier == null)
        {
            // Lost the bottom tier.
            await assignmentService.DeleteAsync([assignment.Id]);
            return;
        }

        var isNewTier = assignment?.TierId != decision.ToTier.Id;

        assignment ??= NewAssignment(holder);
        assignment.HolderName = await GetHolderNameAsync(holder);
        assignment.TierId = decision.ToTier.Id;
        assignment.Source = LoyaltyTiers.Sources.Auto;
        assignment.ReviewDate = decision.ReviewDate;
        assignment.GraceUntil = decision.GraceUntil;

        if (isNewTier)
        {
            assignment.AssignedDate = now;
        }

        await assignmentService.SaveChangesAsync([assignment]);
    }

    /// <summary>
    /// Puts the tier's customer group on the holder and takes the other tiers' groups of the store off it.
    /// </summary>
    protected virtual async Task SyncMemberGroupsAsync(LoyaltyTierHolder holder, IList<LoyaltyTier> tiers, LoyaltyTier tier)
    {
        var memberId = holder.IsOrganization
            ? holder.HolderId
            : (await memberResolver.ResolveMemberByIdAsync(holder.HolderId))?.Id;

        if (memberId.IsNullOrEmpty())
        {
            return;
        }

        var member = await memberService.GetByIdAsync(memberId, MemberResponseGroup.Full.ToString());
        if (member == null)
        {
            return;
        }

        var current = member.Groups ?? [];
        var groups = GetTierGroups(current, tiers, tier);
        if (groups.Count == current.Count && groups.All(x => current.Contains(x, StringComparer.OrdinalIgnoreCase)))
        {
            return;
        }

        member.Groups = groups;
        await memberService.SaveChangesAsync([member]);
    }

    /// <summary>
    /// The member's groups with every tier group of the store taken off and the given tier's group put on.
    /// </summary>
    protected static List<string> GetTierGroups(IList<string> memberGroups, IList<LoyaltyTier> tiers, LoyaltyTier tier)
    {
        var tierGroups = tiers.Select(x => x.GetMemberGroup()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var targetGroup = tier?.GetMemberGroup();

        var groups = memberGroups.Where(x => !tierGroups.Contains(x)).ToList();
        if (!targetGroup.IsNullOrEmpty())
        {
            groups.Add(targetGroup);
        }

        return groups;
    }

    protected virtual async Task<IList<string>> GetCandidateHolderIdsAsync(Store store, string holderType)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var assignmentCriteria = AbstractTypeFactory<LoyaltyTierAssignmentSearchCriteria>.TryCreateInstance();
        assignmentCriteria.StoreId = store.Id;
        assignmentCriteria.HolderType = holderType;
        assignmentCriteria.Take = LoyaltyTiers.PageSize;

        await foreach (var page in assignmentSearchService.SearchBatchesNoCloneAsync(assignmentCriteria))
        {
            result.AddRange(page.Results.Select(x => x.HolderId));
        }

        // Holders that ordered within the longest window any tier looks at.
        var tiers = await GetTiersAsync(store.Id);
        var now = DateTime.UtcNow;
        var lookbackStart = tiers
            .Where(x => x.IsActive && !x.IsManualOnly)
            .SelectMany(x => new[] { x.EntryRules, x.GetRetentionRules() })
            .Select(x => (x?.Period ?? new LoyaltyTierPeriod()).GetStart(now, null))
            .DefaultIfEmpty(now.AddMonths(-DefaultLookbackMonths))
            .Min();

        var orderCriteria = AbstractTypeFactory<CustomerOrderSearchCriteria>.TryCreateInstance();
        orderCriteria.StoreIds = [store.Id];
        orderCriteria.StartDate = lookbackStart;
        orderCriteria.WithPrototypes = false;
        orderCriteria.ResponseGroup = OrdersModule.Core.Model.CustomerOrderResponseGroup.Default.ToString();
        orderCriteria.Take = LoyaltyTiers.PageSize;

        Func<CustomerOrder, string> holderId = holderType == LoyaltyTiers.HolderTypes.Organization
            ? x => x.OrganizationId
            : x => x.CustomerId;

        await foreach (var orders in customerOrderSearchService.SearchBatchesNoCloneAsync(orderCriteria).Select(page => page.Results))
        {
            result.AddRange(orders.Select(holderId).Where(x => !x.IsNullOrEmpty()));
        }

        return result.ToList();
    }

    protected virtual async Task<IList<LoyaltyTier>> GetTiersAsync(string storeId)
    {
        var criteria = AbstractTypeFactory<LoyaltyTierSearchCriteria>.TryCreateInstance();
        criteria.StoreId = storeId;
        criteria.Take = LoyaltyTiers.PageSize;

        return (await tierSearchService.SearchNoCloneAsync(criteria)).Results;
    }

    protected virtual async Task<LoyaltyTierAssignment> GetAssignmentAsync(LoyaltyTierHolder holder)
    {
        var criteria = AbstractTypeFactory<LoyaltyTierAssignmentSearchCriteria>.TryCreateInstance();
        criteria.StoreId = holder.StoreId;
        criteria.HolderType = holder.HolderType;
        criteria.HolderIds = [holder.HolderId];
        criteria.Take = 1;

        // A clone: callers modify and save it.
        return (await assignmentSearchService.SearchAsync(criteria)).Results.FirstOrDefault();
    }

    protected virtual Task<LoyaltyTierMetrics> GetMetricsAsync(LoyaltyTierHolder holder, LoyaltyTierRuleSet ruleSet, LoyaltyTierAssignment assignment)
    {
        var now = DateTime.UtcNow;
        var start = (ruleSet?.Period ?? new LoyaltyTierPeriod()).GetStart(now, assignment?.AssignedDate);
        return metricsService.GetMetricsAsync(holder, start, now);
    }

    protected virtual async Task<string> GetHolderNameAsync(LoyaltyTierHolder holder)
    {
        var member = holder.IsOrganization
            ? await memberService.GetByIdAsync(holder.HolderId, MemberResponseGroup.Default.ToString())
            : await memberResolver.ResolveMemberByIdAsync(holder.HolderId);

        return member?.Name;
    }

    protected virtual Task AddHistoryAsync(LoyaltyTierHolder holder, string fromTierId, string toTierId, string changeType, string reason, LoyaltyTierMetrics metrics)
    {
        var history = AbstractTypeFactory<LoyaltyTierHistory>.TryCreateInstance();
        history.StoreId = holder.StoreId;
        history.HolderType = holder.HolderType;
        history.HolderId = holder.HolderId;
        history.FromTierId = fromTierId;
        history.ToTierId = toTierId;
        history.ChangeType = changeType;
        history.Reason = reason;
        history.Metrics = metrics;

        return historyService.SaveChangesAsync([history]);
    }

    protected static LoyaltyTierHolder CreateHolder(string storeId, string holderType, string holderId)
    {
        return new LoyaltyTierHolder { StoreId = storeId, HolderType = holderType, HolderId = holderId };
    }

    protected static LoyaltyTierAssignment NewAssignment(LoyaltyTierHolder holder)
    {
        var assignment = AbstractTypeFactory<LoyaltyTierAssignment>.TryCreateInstance();
        assignment.StoreId = holder.StoreId;
        assignment.HolderType = holder.HolderType;
        assignment.HolderId = holder.HolderId;
        return assignment;
    }

    protected static bool IsTiersEnabled(Store store)
    {
        return store.Settings.GetValue<bool>(Settings.General.Enable)
            && store.Settings.GetValue<bool>(Settings.General.TiersEnable);
    }

    protected static int GetReviewPeriodMonths(Store store)
    {
        var value = store?.Settings.GetValue<int>(Settings.General.TiersReviewPeriodMonths) ?? LoyaltyTiers.DefaultReviewPeriodMonths;
        return value > 0 ? value : LoyaltyTiers.DefaultReviewPeriodMonths;
    }

    protected static int GetGracePeriodDays(Store store)
    {
        var value = store?.Settings.GetValue<int>(Settings.General.TiersGracePeriodDays) ?? 0;
        return Math.Max(value, 0);
    }
}
