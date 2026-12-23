using System;
using System.Threading.Tasks;
using GraphQL;
using GraphQL.Types;
using Microsoft.Extensions.DependencyInjection;
using VirtoCommerce.CoreModule.Core.Currency;
using VirtoCommerce.Loyalty.Core;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Loyalty.Core.Services;
using VirtoCommerce.Platform.Core.Common;
using VirtoCommerce.StoreModule.Core.Services;
using VirtoCommerce.Xapi.Core.Extensions;
using VirtoCommerce.Xapi.Core.Schemas;

namespace VirtoCommerce.Loyalty.ExperienceApi.Schemas;

public class LoyaltyTierType : ExtendableGraphType<LoyaltyTier>
{
    public LoyaltyTierType()
    {
        Name = "LoyaltyTier";
        Description = "A loyalty tier of the store.";

        Field(x => x.Id).Description("The tier identifier.");
        Field(x => x.Code).Description("The tier code, unique within the store.");
        Field<StringGraphType>("name")
            .Description("The localized tier name.")
            .Resolve(context =>
            {
                var cultureName = context.GetArgumentOrValue<string>("cultureName");
                return context.Source.LocalizedName?.GetValue(cultureName) ?? context.Source.Name;
            });
        Field<StringGraphType>("description")
            .Description("The localized tier description.")
            .Resolve(context =>
            {
                var cultureName = context.GetArgumentOrValue<string>("cultureName");
                return context.Source.Description?.GetValue(cultureName);
            });
        Field(x => x.Level).Description("The tier order, 1 = lowest.");
        Field(x => x.Color, nullable: true).Description("The display colour.");
        Field(x => x.IconUrl, nullable: true).Description("The icon URL.");
        Field(x => x.PointsMultiplier).Description("The multiplier applied to loyalty points earned in this tier.");
        Field(x => x.IsManualOnly).Description("The tier is assigned by hand only.");
        Field<ListGraphType<LoyaltyTierRuleType>>("entryRules")
            .Description("What must be reached to enter the tier; empty when nothing is required.")
            .Resolve(context => context.Source.EntryRules?.Rules);
        Field<StringGraphType>("entryRulesOperator")
            .Description("All: every entry rule must be met. Any: one is enough.")
            .Resolve(context => context.Source.EntryRules?.Operator);
        Field<IntGraphType>("entryPeriodMonths")
            .Description("Length of the rolling window the entry rules are measured over; null for other kinds of period.")
            .Resolve(context => context.Source.EntryRules?.Period is { Type: ModuleConstants.LoyaltyTiers.PeriodTypes.RollingMonths } period ? period.Months : null);
    }
}

public class LoyaltyTierRuleType : ExtendableGraphType<LoyaltyTierRule>
{
    public LoyaltyTierRuleType()
    {
        Name = "LoyaltyTierRule";
        Description = "A requirement of a tier.";

        Field(x => x.Metric).Description("OrderTotal, OrderCount or PointsEarned.");
        Field(x => x.Value).Description("The minimum value the metric must reach.");
    }
}

public class LoyaltyTierRuleProgressType : ExtendableGraphType<LoyaltyTierRuleProgress>
{
    public LoyaltyTierRuleProgressType()
    {
        Name = "LoyaltyTierRuleProgress";
        Description = "Progress on one tier rule.";

        Field(x => x.Metric).Description("OrderTotal, OrderCount or PointsEarned.");
        Field(x => x.Current).Description("The value reached in the rule's period.");
        Field(x => x.Target).Description("The value the rule requires.");
        Field(x => x.Remaining).Description("What is still missing; 0 when met.");
        Field(x => x.Percent).Description("Progress in percent, 0-100.");
        Field(x => x.IsMet).Description("The rule is met.");
    }
}

public class LoyaltyTierStatusType : ExtendableGraphType<LoyaltyTierStatus>
{
    private const int SavingsPeriodMonths = 12;

    public LoyaltyTierStatusType()
    {
        Name = "LoyaltyTierStatus";
        Description = "The tier standing of the current customer, or of their organization when the store calculates loyalty per organization.";

        Field(x => x.HolderType, nullable: true).Description("Organization or Customer.");
        Field<LoyaltyTierType>("currentTier").Description("The tier held now; null when none.").Resolve(context => context.Source.CurrentTier);
        Field<LoyaltyTierType>("nextTier").Description("The next tier up; null at the top.").Resolve(context => context.Source.NextTier);
        Field<ListGraphType<LoyaltyTierRuleProgressType>>("nextTierProgress")
            .Description("Progress towards the next tier's entry rules.")
            .Resolve(context => context.Source.NextTierProgress);
        Field<ListGraphType<LoyaltyTierRuleProgressType>>("retentionProgress")
            .Description("Progress towards keeping the current tier at the review date.")
            .Resolve(context => context.Source.RetentionProgress);
        Field(x => x.AssignedDate, nullable: true).Description("When the current tier was reached.");
        Field(x => x.ReviewDate, nullable: true).Description("When retention is next reviewed.");
        Field(x => x.GraceUntil, nullable: true).Description("End of the grace period, when retention failed.");
        Field(x => x.IsLocked).Description("The tier is locked by an administrator.");
        Field(x => x.IsAtRisk).Description("Retention rules are not met today.");
        Field(x => x.PointsMultiplier).Description("The points multiplier of the current tier.");
        Field<ListGraphType<LoyaltyTierType>>("tiers")
            .Description("All active tiers of the store, lowest first.")
            .Resolve(context => context.Source.Tiers);
        // Reads the orders of a year, so it runs only when the field is requested.
        Field<MoneyType>("savedTotal")
            .Description("What the tier prices saved in the last 12 months, in the store currency; promotions are not counted.")
            .ResolveAsync(ResolveSavedTotalAsync);
    }

    private static async Task<object> ResolveSavedTotalAsync(IResolveFieldContext<LoyaltyTierStatus> context)
    {
        var status = context.Source;
        var store = await context.RequestServices.GetRequiredService<IStoreService>().GetNoCloneAsync(status.StoreId);
        if (string.IsNullOrEmpty(store?.DefaultCurrency))
        {
            return null;
        }

        var currencies = await context.RequestServices.GetRequiredService<ICurrencyService>().GetAllCurrenciesAsync();
        context.SetCurrencies(currencies, context.GetArgumentOrValue<string>("cultureName"));

        var holder = new LoyaltyTierHolder { StoreId = status.StoreId, HolderType = status.HolderType, HolderId = status.HolderId };
        var now = DateTime.UtcNow;
        var amount = await context.RequestServices.GetRequiredService<ILoyaltyTierSavingsService>()
            .GetSavingsAsync(holder, now.AddMonths(-SavingsPeriodMonths), now, store.DefaultCurrency);

        return new Money(amount, context.GetCurrencyByCode(store.DefaultCurrency));
    }
}

public class LoyaltyTierPriceType : ExtendableGraphType<LoyaltyTierPrice>
{
    public LoyaltyTierPriceType()
    {
        Name = "LoyaltyTierPrice";
        Description = "The price of a product for the current customer if their tier were the given tier.";

        Field(x => x.ProductId).Description("The product identifier.");
        Field<LoyaltyTierType>("tier").Description("The tier the price applies to.").Resolve(context => context.Source.Tier);
        Field<MoneyType>("list")
            .Description("The list price.")
            .Resolve(context => new Money(context.Source.List, context.GetCurrencyByCode(context.Source.CurrencyCode)));
        Field<MoneyType>("sale")
            .Description("The sale price; null when the price list sets none.")
            .Resolve(context => context.Source.Sale is null ? null : new Money(context.Source.Sale.Value, context.GetCurrencyByCode(context.Source.CurrencyCode)));
        Field<MoneyType>("actual")
            .Description("The price the customer pays: the sale price when it is lower than the list price, otherwise the list price.")
            .Resolve(context => new Money(context.Source.Actual, context.GetCurrencyByCode(context.Source.CurrencyCode)));
    }
}
