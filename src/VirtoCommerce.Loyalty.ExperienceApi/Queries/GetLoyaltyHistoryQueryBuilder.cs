using System.Threading.Tasks;
using GraphQL;
using Microsoft.AspNetCore.Authorization;
using VirtoCommerce.CoreModule.Core.Currency;
using VirtoCommerce.Loyalty.Core.Models;
using VirtoCommerce.Loyalty.ExperienceApi.Authorization;
using VirtoCommerce.Loyalty.ExperienceApi.Queries;
using VirtoCommerce.Loyalty.ExperienceApi.Schemas;
using VirtoCommerce.Xapi.Core.BaseQueries;
using VirtoCommerce.Xapi.Core.Extensions;
using VirtoCommerce.Xapi.Core.Security.Authorization;

namespace VirtoCommerce.QuoteModule.ExperienceApi.Queries;

public class GetLoyaltyHistoryQueryBuilder : SearchQueryBuilder<GetLoyaltyHistoryQuery, LoyaltyBalanceOperationLogSearchResult, LoyaltyBalanceOperationLog, LoyaltyOperationLogType>
{
    protected override string Name => "loyaltyPointsHistory";

    private readonly ICurrencyService _currencyService;

    public GetLoyaltyHistoryQueryBuilder(IAuthorizationService authorizationService, ICurrencyService currencyService)
        : base(authorizationService)
    {
        _currencyService = currencyService;
    }

    protected override async Task BeforeMediatorSend(IResolveFieldContext<object> context, GetLoyaltyHistoryQuery request)
    {
        if (!context.IsAuthenticated())
        {
            throw AuthorizationError.AnonymousAccessDenied();
        }

        await Authorize(context, request, new CanAccessLoyaltyAuthorizationRequirement());

        // Field resolvers read cultureName through GetArgumentOrValue to localize mission names.
        context.CopyArgumentsToUserContext();

        var currencies = await _currencyService.GetAllCurrenciesAsync();
        context.SetCurrencies(currencies, request.CultureName);

        await base.BeforeMediatorSend(context, request);
    }
}
