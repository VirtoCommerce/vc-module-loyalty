using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Loyalty.Core.Services;
using VirtoCommerce.OrdersModule.Core.Model;
using VirtoCommerce.OrdersModule.Core.Model.Search;
using VirtoCommerce.OrdersModule.Core.Services;
using VirtoCommerce.Platform.Core.Common;

namespace VirtoCommerce.Loyalty.Data.Services.Tiers;

/// <summary>
/// Computes what the tier prices saved a holder from its orders, on demand.
/// </summary>
public class LoyaltyTierSavingsService(ICustomerOrderSearchService customerOrderSearchService) : ILoyaltyTierSavingsService
{
    private const int BatchSize = 100;

    private const CustomerOrderResponseGroup ResponseGroup =
        CustomerOrderResponseGroup.WithItems | CustomerOrderResponseGroup.WithPrices | CustomerOrderResponseGroup.WithDiscounts;

    public virtual async Task<decimal> GetSavingsAsync(LoyaltyTierHolder holder, DateTime start, DateTime end, string currencyCode)
    {
        var criteria = AbstractTypeFactory<CustomerOrderSearchCriteria>.TryCreateInstance();
        criteria.StoreIds = [holder.StoreId];
        criteria.StartDate = start;
        criteria.EndDate = end;
        criteria.WithPrototypes = false;
        criteria.ResponseGroup = ResponseGroup.ToString();
        criteria.Take = BatchSize;

        if (holder.IsOrganization)
        {
            criteria.OrganizationId = holder.HolderId;
        }
        else
        {
            criteria.CustomerId = holder.HolderId;
        }

        var result = 0m;

        await foreach (var page in customerOrderSearchService.SearchBatchesNoCloneAsync(criteria))
        {
            result += GetSavings(page.Results, currencyCode);
        }

        return result;
    }

    public static decimal GetSavings(IEnumerable<CustomerOrder> orders, string currencyCode)
    {
        return orders
            .Where(x => !x.IsCancelled && x.Currency.EqualsIgnoreCase(currencyCode))
            .Sum(GetSavings);
    }

    /// <summary>
    /// A line's discount holds both the price list's reduction and the promotions; the promotions are itemized in Discounts.
    /// </summary>
    public static decimal GetSavings(CustomerOrder order)
    {
        return order.Items?
            .Where(x => !x.IsCancelled && !x.IsGift.GetValueOrDefault())
            .Sum(x => Math.Max(0m, x.DiscountTotal - (x.Discounts?.Sum(d => d.DiscountAmount) ?? 0m) * x.Quantity)) ?? 0m;
    }
}
