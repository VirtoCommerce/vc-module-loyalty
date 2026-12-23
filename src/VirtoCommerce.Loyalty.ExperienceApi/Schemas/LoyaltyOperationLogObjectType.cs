using GraphQL.Types;
using VirtoCommerce.CoreModule.Core.Currency;
using VirtoCommerce.Loyalty.Core.Models;
using VirtoCommerce.Xapi.Core.Extensions;
using VirtoCommerce.Xapi.Core.Schemas;

namespace VirtoCommerce.Loyalty.ExperienceApi.Schemas;

public class LoyaltyOperationLogObjectType : ExtendableGraphType<LoyaltyOperationLogObject>
{
    public LoyaltyOperationLogObjectType()
    {
        Name = "LoyaltyOperationLogObject";
        Description = "Represents the object associated with a loyalty program operation log entry.";

        Field(x => x.Type).Description("The type of the object associated with the operation.");

        Field(x => x.OrderId, nullable: true).Description("The identifier of the order associated with the operation, if applicable.");
        Field(x => x.OrderNumber, nullable: true).Description("The number of the order associated with the operation, if applicable.");
        Field<MoneyType>("orderTotal")
            .Description("The total of the order associated with the operation, if applicable.")
            .Resolve(context => context.Source.OrderTotal is null || string.IsNullOrEmpty(context.Source.OrderCurrency)
                ? null
                : new Money(context.Source.OrderTotal.Value, context.GetCurrencyByCode(context.Source.OrderCurrency)));
        Field<StringGraphType>("missionName")
            .Description("The localized name of the mission the points were earned for, if applicable.")
            .Resolve(context =>
            {
                var mission = context.Source.Mission;
                var localizedName = mission?.LocalizedName?.GetValue(context.GetArgumentOrValue<string>("cultureName"));
                return string.IsNullOrEmpty(localizedName) ? mission?.Name : localizedName;
            });
    }
}
