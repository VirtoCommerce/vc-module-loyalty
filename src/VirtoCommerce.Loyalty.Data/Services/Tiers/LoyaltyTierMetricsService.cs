using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VirtoCommerce.Loyalty.Core;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Loyalty.Core.Services;
using VirtoCommerce.Loyalty.Data.Repositories;
using VirtoCommerce.OrdersModule.Core.Model;
using VirtoCommerce.OrdersModule.Core.Model.Search;
using VirtoCommerce.OrdersModule.Core.Services;
using VirtoCommerce.Platform.Core.Common;

namespace VirtoCommerce.Loyalty.Data.Services.Tiers;

/// <summary>
/// Computes a holder's metrics from its orders and its loyalty operation log, on demand.
/// </summary>
public class LoyaltyTierMetricsService(
    ICustomerOrderSearchService customerOrderSearchService,
    Func<ILoyaltyRepository> repositoryFactory)
    : ILoyaltyTierMetricsService
{
    private const int BatchSize = 100;

    public virtual async Task<LoyaltyTierMetrics> GetMetricsAsync(LoyaltyTierHolder holder, DateTime start, DateTime end)
    {
        var result = new LoyaltyTierMetrics { PeriodStart = start, PeriodEnd = end };

        var criteria = AbstractTypeFactory<CustomerOrderSearchCriteria>.TryCreateInstance();
        criteria.StoreIds = [holder.StoreId];
        criteria.StartDate = start;
        criteria.EndDate = end;
        criteria.WithPrototypes = false;
        criteria.ResponseGroup = CustomerOrderResponseGroup.WithPrices.ToString();
        criteria.Take = BatchSize;

        if (holder.IsOrganization)
        {
            criteria.OrganizationId = holder.HolderId;
        }
        else
        {
            criteria.CustomerId = holder.HolderId;
        }

        await foreach (var page in customerOrderSearchService.SearchBatchesNoCloneAsync(criteria))
        {
            foreach (var order in page.Results.Where(x => !x.IsCancelled))
            {
                result.OrderCount++;
                result.OrderTotal += order.Total;
            }
        }

        using var repository = repositoryFactory();
        var logs = repository.LoyaltyBalanceOperationLogs
            .Where(x => x.OperationType == ModuleConstants.LoyaltyPrograms.EarnedOperationType
                && x.CreatedDate >= start && x.CreatedDate <= end);

        logs = holder.IsOrganization
            ? logs.Where(x => x.OrganizationId == holder.HolderId)
            : logs.Where(x => x.UserId == holder.HolderId && x.OrganizationId == null);

        result.PointsEarned = await logs.SumAsync(x => (decimal?)x.Amount) ?? 0m;

        return result;
    }
}
