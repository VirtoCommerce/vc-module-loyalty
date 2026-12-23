using System.Linq;
using System.Threading.Tasks;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Loyalty.Core.Services;
using VirtoCommerce.Loyalty.Data.BackgroundJobs;
using VirtoCommerce.OrdersModule.Core.Events;
using VirtoCommerce.OrdersModule.Core.Services;
using VirtoCommerce.Platform.Core.Common;
using VirtoCommerce.Platform.Core.Events;
using VirtoCommerce.Platform.Core.Jobs;
using static VirtoCommerce.Loyalty.Core.ModuleConstants;

namespace VirtoCommerce.Loyalty.Data.Handlers;

/// <summary>
/// Real-time tier evaluation: a newly placed order can lift its holder to a higher tier straight away.
/// Retention and downgrades are left to the scheduled review.
/// </summary>
public class LoyaltyTierHandler(
    ILoyaltyTierEvaluationService tierEvaluationService,
    ICustomerOrderService customerOrderService)
    : IEventHandler<OrderChangedEvent>
{
    public virtual Task Handle(OrderChangedEvent message)
    {
        var orderIds = message.ChangedEntries
            .Where(x => x.EntryState == EntryState.Added)
            .Select(x => x.NewEntry)
            .Where(x => !x.IsPrototype)
            .Select(x => x.Id)
            .Distinct()
            .ToArray();

        if (orderIds.Length > 0)
        {
            // The static facade, not an injected IBackgroundJob: this handler is resolved once by RegisterEventHandler.
            return BackgroundJob.Enqueue<ProcessLoyaltyTiersJob>(new ProcessLoyaltyTiersJobPayload { OrderIds = orderIds });
        }

        return Task.CompletedTask;
    }

    public virtual async Task ProcessOrdersAsync(string[] orderIds)
    {
        var orders = await customerOrderService.GetNoCloneAsync(orderIds);

        var holders = new System.Collections.Generic.Dictionary<string, LoyaltyTierHolder>();
        foreach (var order in orders)
        {
            var holder = await tierEvaluationService.ResolveHolderAsync(order.StoreId, order.CustomerId, order.OrganizationId);
            if (holder != null)
            {
                holders.TryAdd(holder.LockKey, holder);
            }
        }

        foreach (var holder in holders.Values)
        {
            await tierEvaluationService.EvaluateAsync(holder, LoyaltyTiers.EvaluationModes.Realtime, dryRun: false);
        }
    }
}
