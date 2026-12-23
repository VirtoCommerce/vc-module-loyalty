using System.Collections.Generic;
using VirtoCommerce.CoreModule.Core.Common;
using VirtoCommerce.Loyalty.Data.Services.Tiers;
using VirtoCommerce.OrdersModule.Core.Model;
using Xunit;

namespace VirtoCommerce.Loyalty.Tests;

[Trait("Category", "Unit")]
public class LoyaltyTierSavingsServiceTests
{
    [Fact]
    public void GetSavings_CountsThePriceListReduction()
    {
        // list 399, tier price 387, 10 cases
        var order = Order("MXN", Line(quantity: 10, discountTotal: 120m));

        Assert.Equal(120m, LoyaltyTierSavingsService.GetSavings(order));
    }

    [Fact]
    public void GetSavings_LeavesPromotionsOut()
    {
        // 12 per case from the tier price and 40 per case from a promotion
        var order = Order("MXN", Line(quantity: 10, discountTotal: 520m, promotionPerUnit: 40m));

        Assert.Equal(120m, LoyaltyTierSavingsService.GetSavings(order));
    }

    [Fact]
    public void GetSavings_SkipsGiftsAndCancelledLines()
    {
        var gift = Line(quantity: 1, discountTotal: 399m);
        gift.IsGift = true;
        var cancelled = Line(quantity: 1, discountTotal: 12m);
        cancelled.IsCancelled = true;

        Assert.Equal(0m, LoyaltyTierSavingsService.GetSavings(Order("MXN", gift, cancelled)));
    }

    [Fact]
    public void GetSavings_SkipsCancelledOrdersAndOtherCurrencies()
    {
        var cancelled = Order("MXN", Line(quantity: 1, discountTotal: 50m));
        cancelled.IsCancelled = true;

        CustomerOrder[] orders =
        [
            Order("MXN", Line(quantity: 2, discountTotal: 24m)),
            Order("USD", Line(quantity: 2, discountTotal: 24m)),
            cancelled,
        ];

        Assert.Equal(24m, LoyaltyTierSavingsService.GetSavings(orders, "MXN"));
    }

    private static CustomerOrder Order(string currency, params LineItem[] items)
    {
        return new CustomerOrder { Currency = currency, Items = items };
    }

    private static LineItem Line(int quantity, decimal discountTotal, decimal promotionPerUnit = 0m)
    {
        return new LineItem
        {
            Quantity = quantity,
            DiscountTotal = discountTotal,
            Discounts = promotionPerUnit > 0m ? new List<Discount> { new() { DiscountAmount = promotionPerUnit } } : [],
        };
    }
}
