using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using VirtoCommerce.Loyalty.Core.Events;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Loyalty.Core.Services;
using VirtoCommerce.Loyalty.Data.Models;
using VirtoCommerce.Loyalty.Data.Repositories;
using VirtoCommerce.Platform.Core.Caching;
using VirtoCommerce.Platform.Core.Common;
using VirtoCommerce.Platform.Core.Events;
using VirtoCommerce.Platform.Core.GenericCrud;
using VirtoCommerce.Platform.Data.GenericCrud;

namespace VirtoCommerce.Loyalty.Data.Services.Tiers;

public class LoyaltyTierService(
    Func<ILoyaltyRepository> repositoryFactory,
    IPlatformMemoryCache platformMemoryCache,
    IEventPublisher eventPublisher)
    : CrudService<LoyaltyTier, LoyaltyTierEntity, LoyaltyTierChangingEvent, LoyaltyTierChangedEvent>
        (repositoryFactory, platformMemoryCache, eventPublisher),
        ILoyaltyTierService
{
    protected override Task<IList<LoyaltyTierEntity>> LoadEntities(IRepository repository, IList<string> ids, string responseGroup)
    {
        return ((ILoyaltyRepository)repository).GetLoyaltyTiersByIdsAsync(ids, responseGroup);
    }
}

public class LoyaltyTierSearchService(
    Func<ILoyaltyRepository> repositoryFactory,
    IPlatformMemoryCache platformMemoryCache,
    ILoyaltyTierService crudService,
    IOptions<CrudOptions> crudOptions)
    : SearchService<LoyaltyTierSearchCriteria, LoyaltyTierSearchResult, LoyaltyTier, LoyaltyTierEntity>
        (repositoryFactory, platformMemoryCache, crudService, crudOptions),
        ILoyaltyTierSearchService
{
    protected override IQueryable<LoyaltyTierEntity> BuildQuery(IRepository repository, LoyaltyTierSearchCriteria criteria)
    {
        var query = ((ILoyaltyRepository)repository).LoyaltyTiers;

        if (!criteria.StoreId.IsNullOrEmpty())
        {
            query = query.Where(x => x.StoreId == criteria.StoreId);
        }

        if (criteria.IsActive != null)
        {
            query = query.Where(x => x.IsActive == criteria.IsActive.Value);
        }

        if (!criteria.Code.IsNullOrEmpty())
        {
            query = query.Where(x => x.Code == criteria.Code);
        }

        if (!criteria.Keyword.IsNullOrEmpty())
        {
            query = query.Where(x => x.Name.Contains(criteria.Keyword) || x.Code.Contains(criteria.Keyword));
        }

        return query;
    }

    protected override IList<SortInfo> BuildSortExpression(LoyaltyTierSearchCriteria criteria)
    {
        var sortInfos = criteria.SortInfos;

        if (sortInfos.IsNullOrEmpty())
        {
            sortInfos =
            [
                new SortInfo { SortColumn = nameof(LoyaltyTierEntity.Level) },
                new SortInfo { SortColumn = nameof(LoyaltyTierEntity.Id) },
            ];
        }

        return sortInfos;
    }
}

public class LoyaltyTierAssignmentService(
    Func<ILoyaltyRepository> repositoryFactory,
    IPlatformMemoryCache platformMemoryCache,
    IEventPublisher eventPublisher)
    : CrudService<LoyaltyTierAssignment, LoyaltyTierAssignmentEntity, LoyaltyTierAssignmentChangingEvent, LoyaltyTierAssignmentChangedEvent>
        (repositoryFactory, platformMemoryCache, eventPublisher),
        ILoyaltyTierAssignmentService
{
    protected override Task<IList<LoyaltyTierAssignmentEntity>> LoadEntities(IRepository repository, IList<string> ids, string responseGroup)
    {
        return ((ILoyaltyRepository)repository).GetLoyaltyTierAssignmentsByIdsAsync(ids, responseGroup);
    }
}

public class LoyaltyTierAssignmentSearchService(
    Func<ILoyaltyRepository> repositoryFactory,
    IPlatformMemoryCache platformMemoryCache,
    ILoyaltyTierAssignmentService crudService,
    IOptions<CrudOptions> crudOptions)
    : SearchService<LoyaltyTierAssignmentSearchCriteria, LoyaltyTierAssignmentSearchResult, LoyaltyTierAssignment, LoyaltyTierAssignmentEntity>
        (repositoryFactory, platformMemoryCache, crudService, crudOptions),
        ILoyaltyTierAssignmentSearchService
{
    protected override IQueryable<LoyaltyTierAssignmentEntity> BuildQuery(IRepository repository, LoyaltyTierAssignmentSearchCriteria criteria)
    {
        var query = ((ILoyaltyRepository)repository).LoyaltyTierAssignments;

        query = ApplyHolderFilters(query, criteria);
        query = ApplyStateFilters(query, criteria);

        return query;
    }

    protected static IQueryable<LoyaltyTierAssignmentEntity> ApplyHolderFilters(IQueryable<LoyaltyTierAssignmentEntity> query, LoyaltyTierAssignmentSearchCriteria criteria)
    {
        if (!criteria.StoreId.IsNullOrEmpty())
        {
            query = query.Where(x => x.StoreId == criteria.StoreId);
        }

        if (!criteria.HolderType.IsNullOrEmpty())
        {
            query = query.Where(x => x.HolderType == criteria.HolderType);
        }

        if (!criteria.HolderIds.IsNullOrEmpty())
        {
            query = query.Where(x => criteria.HolderIds.Contains(x.HolderId));
        }

        if (!criteria.Keyword.IsNullOrEmpty())
        {
            query = query.Where(x => x.HolderName.Contains(criteria.Keyword) || x.HolderId.Contains(criteria.Keyword));
        }

        return query;
    }

    protected static IQueryable<LoyaltyTierAssignmentEntity> ApplyStateFilters(IQueryable<LoyaltyTierAssignmentEntity> query, LoyaltyTierAssignmentSearchCriteria criteria)
    {
        if (!criteria.TierId.IsNullOrEmpty())
        {
            query = query.Where(x => x.TierId == criteria.TierId);
        }

        if (criteria.IsLocked != null)
        {
            query = query.Where(x => x.IsLocked == criteria.IsLocked.Value);
        }

        if (criteria.DueBefore != null)
        {
            var dueBefore = criteria.DueBefore.Value;
            query = query.Where(x => (x.ReviewDate != null && x.ReviewDate <= dueBefore) || (x.GraceUntil != null && x.GraceUntil <= dueBefore));
        }

        return query;
    }

    protected override IList<SortInfo> BuildSortExpression(LoyaltyTierAssignmentSearchCriteria criteria)
    {
        var sortInfos = criteria.SortInfos;

        if (sortInfos.IsNullOrEmpty())
        {
            sortInfos =
            [
                new SortInfo { SortColumn = nameof(LoyaltyTierAssignmentEntity.ModifiedDate), SortDirection = SortDirection.Descending },
                new SortInfo { SortColumn = nameof(LoyaltyTierAssignmentEntity.Id) },
            ];
        }

        return sortInfos;
    }
}

public class LoyaltyTierHistoryService(
    Func<ILoyaltyRepository> repositoryFactory,
    IPlatformMemoryCache platformMemoryCache,
    IEventPublisher eventPublisher)
    : CrudService<LoyaltyTierHistory, LoyaltyTierHistoryEntity, LoyaltyTierHistoryChangingEvent, LoyaltyTierHistoryChangedEvent>
        (repositoryFactory, platformMemoryCache, eventPublisher),
        ILoyaltyTierHistoryService
{
    protected override Task<IList<LoyaltyTierHistoryEntity>> LoadEntities(IRepository repository, IList<string> ids, string responseGroup)
    {
        return ((ILoyaltyRepository)repository).GetLoyaltyTierHistoriesByIdsAsync(ids, responseGroup);
    }
}

public class LoyaltyTierHistorySearchService(
    Func<ILoyaltyRepository> repositoryFactory,
    IPlatformMemoryCache platformMemoryCache,
    ILoyaltyTierHistoryService crudService,
    IOptions<CrudOptions> crudOptions)
    : SearchService<LoyaltyTierHistorySearchCriteria, LoyaltyTierHistorySearchResult, LoyaltyTierHistory, LoyaltyTierHistoryEntity>
        (repositoryFactory, platformMemoryCache, crudService, crudOptions),
        ILoyaltyTierHistorySearchService
{
    protected override IQueryable<LoyaltyTierHistoryEntity> BuildQuery(IRepository repository, LoyaltyTierHistorySearchCriteria criteria)
    {
        var query = ((ILoyaltyRepository)repository).LoyaltyTierHistories;

        if (!criteria.StoreId.IsNullOrEmpty())
        {
            query = query.Where(x => x.StoreId == criteria.StoreId);
        }

        if (!criteria.HolderType.IsNullOrEmpty())
        {
            query = query.Where(x => x.HolderType == criteria.HolderType);
        }

        if (!criteria.HolderId.IsNullOrEmpty())
        {
            query = query.Where(x => x.HolderId == criteria.HolderId);
        }

        if (!criteria.ChangeType.IsNullOrEmpty())
        {
            query = query.Where(x => x.ChangeType == criteria.ChangeType);
        }

        return query;
    }

    protected override IList<SortInfo> BuildSortExpression(LoyaltyTierHistorySearchCriteria criteria)
    {
        var sortInfos = criteria.SortInfos;

        if (sortInfos.IsNullOrEmpty())
        {
            sortInfos =
            [
                new SortInfo { SortColumn = nameof(LoyaltyTierHistoryEntity.CreatedDate), SortDirection = SortDirection.Descending },
                new SortInfo { SortColumn = nameof(LoyaltyTierHistoryEntity.Id) },
            ];
        }

        return sortInfos;
    }
}
