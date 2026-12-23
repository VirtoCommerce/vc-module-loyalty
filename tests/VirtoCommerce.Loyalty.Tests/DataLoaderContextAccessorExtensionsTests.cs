using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GraphQL.DataLoader;
using VirtoCommerce.Loyalty.Core.Models;
using VirtoCommerce.Loyalty.ExperienceApi.Extensions;
using VirtoCommerce.OrdersModule.Core.Model;
using VirtoCommerce.OrdersModule.Core.Services;
using VirtoCommerce.Platform.Core.Security;
using Xunit;

namespace VirtoCommerce.Loyalty.Tests;

[Trait("Category", "Unit")]
public class DataLoaderContextAccessorExtensionsTests
{
    [Fact]
    public async Task LoadLoyaltyObject_MissionProgressObjectType_ResolvesMissionObject()
    {
        var result = await LoadAsync(nameof(LoyaltyMissionProgress));

        Assert.NotNull(result);
        Assert.Equal("Mission", result.Type);
    }

    [Fact]
    public async Task LoadLoyaltyObject_ApplicationUserObjectType_ResolvesRegistrationObject()
    {
        var result = await LoadAsync(nameof(ApplicationUser));

        Assert.NotNull(result);
        Assert.Equal("Registration", result.Type);
    }

    [Fact]
    public async Task LoadLoyaltyObject_UnknownObjectType_ResolvesNull()
    {
        var result = await LoadAsync("SomeUnknownObjectType");

        Assert.Null(result);
    }

    [Fact]
    public async Task LoadLoyaltyObject_CustomerOrderObjectType_ReadsOrderWithPrices()
    {
        var result = await LoadAsync(nameof(CustomerOrder), new FakeOrderService());

        Assert.Equal("CO-1", result.OrderNumber);
        Assert.Equal(5340m, result.OrderTotal);
    }

    private static async Task<LoyaltyOperationLogObject> LoadAsync(string objectType, ICustomerOrderService orderService = null)
    {
        // The order data loader is only dispatched for the CustomerOrder branch, the others need no order service.
        var accessor = new DataLoaderContextAccessor { Context = new DataLoaderContext() };

        var loaderResult = accessor.LoadLoyaltyObject(
            customerOrderService: orderService,
            loaderKey: "loyalty_operation_log_object",
            objectId: "object-id",
            objectType: objectType);

        return await loaderResult.GetResultAsync(CancellationToken.None);
    }

    /// <summary>
    /// Like the real service, leaves the total at zero unless the prices are asked for.
    /// </summary>
    private sealed class FakeOrderService : ICustomerOrderService
    {
        public Task<IList<CustomerOrder>> GetAsync(IList<string> ids, string responseGroup = null, bool clone = true)
        {
            var withPrices = responseGroup == nameof(CustomerOrderResponseGroup.WithPrices);
            IList<CustomerOrder> orders = [.. ids.Select(id => new CustomerOrder { Id = id, Number = "CO-1", Currency = "USD", Total = withPrices ? 5340m : 0m })];

            return Task.FromResult(orders);
        }

        public Task<IList<CustomerOrder>> GetByOuterIdsAsync(IList<string> outerIds, string responseGroup = null, bool clone = true) => throw new NotSupportedException();

        public Task SaveChangesAsync(IList<CustomerOrder> models) => throw new NotSupportedException();

        public Task DeleteAsync(IList<string> ids, bool softDelete = false) => throw new NotSupportedException();
    }
}
