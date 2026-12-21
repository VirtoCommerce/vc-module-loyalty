using GraphQL.Types;
using VirtoCommerce.CoreModule.Core.Currency;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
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
