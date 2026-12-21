using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GraphQL;
using GraphQL.Types;
using Microsoft.AspNetCore.Authorization;
using VirtoCommerce.CoreModule.Core.Currency;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Loyalty.Core.Services;
using VirtoCommerce.Loyalty.ExperienceApi.Authorization;
using VirtoCommerce.Loyalty.ExperienceApi.Schemas;
using VirtoCommerce.Platform.Core.Common;
using VirtoCommerce.Platform.Core.Modularity;
using VirtoCommerce.PricingModule.Core.Model;
using VirtoCommerce.PricingModule.Core.Services;
using VirtoCommerce.StoreModule.Core.Model;
using VirtoCommerce.StoreModule.Core.Services;
using VirtoCommerce.Xapi.Core.BaseQueries;
using VirtoCommerce.Xapi.Core.Extensions;
using VirtoCommerce.Xapi.Core.Infrastructure;
using VirtoCommerce.Xapi.Core.Pipelines;
using VirtoCommerce.Xapi.Core.Security.Authorization;

namespace VirtoCommerce.Loyalty.ExperienceApi.Queries;

public class GetLoyaltyTierPricesQuery : Query<IList<LoyaltyTierPrice>>, ILoyaltyQuery
{
    public string StoreId { get; set; }

    public IList<string> ProductIds { get; set; } = [];

    public string CurrencyCode { get; set; }

    public string CultureName { get; set; }

    public string UserId { get; set; }

    public string OrganizationId { get; set; }

    public override IEnumerable<QueryArgument> GetArguments()
    {
        yield return Argument<NonNullGraphType<StringGraphType>>(nameof(StoreId));
        yield return Argument<NonNullGraphType<ListGraphType<StringGraphType>>>(nameof(ProductIds));
        yield return Argument<StringGraphType>(nameof(CurrencyCode));
        yield return Argument<StringGraphType>(nameof(CultureName));
    }

    public override void Map(IResolveFieldContext context)
    {
        StoreId = context.GetArgument<string>(nameof(StoreId));
        ProductIds = context.GetArgument<List<string>>(nameof(ProductIds)) ?? [];
        CurrencyCode = context.GetArgument<string>(nameof(CurrencyCode));
        CultureName = context.GetArgument<string>(nameof(CultureName));
        UserId = context.GetCurrentUserId();
        OrganizationId = context.GetCurrentOrganizationId();
    }
}

public class GetLoyaltyTierPricesQueryBuilder(IAuthorizationService authorizationService, ICurrencyService currencyService)
    : QueryBuilder<GetLoyaltyTierPricesQuery, IList<LoyaltyTierPrice>, ListGraphType<LoyaltyTierPriceType>>(authorizationService)
{
    protected override string Name => "loyaltyTierPrices";

    protected override async Task BeforeMediatorSend(IResolveFieldContext<object> context, GetLoyaltyTierPricesQuery request)
    {
        if (!context.IsAuthenticated())
        {
            throw AuthorizationError.AnonymousAccessDenied();
        }

        await Authorize(context, request, new CanAccessLoyaltyAuthorizationRequirement());

        context.CopyArgumentsToUserContext();

        await base.BeforeMediatorSend(context, request);
    }

    protected override async Task AfterMediatorSend(IResolveFieldContext<object> context, GetLoyaltyTierPricesQuery request, IList<LoyaltyTierPrice> response)
    {
        var currencies = await currencyService.GetAllCurrenciesAsync();
        context.SetCurrencies(currencies, request.CultureName);

        await base.AfterMediatorSend(context, request, response);
    }
}

public class GetLoyaltyTierPricesQueryHandler(
    ILoyaltyTierSearchService tierSearchService,
    IStoreService storeService,
    IGenericPipelineLauncher pipeline,
    IOptionalDependency<IPricingEvaluatorService> pricingEvaluatorService)
    : IQueryHandler<GetLoyaltyTierPricesQuery, IList<LoyaltyTierPrice>>
{
    private readonly IPricingEvaluatorService _pricingEvaluatorService = pricingEvaluatorService.Value;

    public async Task<IList<LoyaltyTierPrice>> Handle(GetLoyaltyTierPricesQuery request, CancellationToken cancellationToken)
    {
        var productIds = request.ProductIds?.Where(x => !string.IsNullOrEmpty(x)).Distinct().ToArray() ?? [];
        if (_pricingEvaluatorService == null || productIds.Length == 0)
        {
            return [];
        }

        var store = await storeService.GetNoCloneAsync(request.StoreId, nameof(StoreResponseGroup.StoreInfo));
        if (store == null)
        {
            return [];
        }

        var tiers = (await tierSearchService.SearchAsync(new LoyaltyTierSearchCriteria
        {
            StoreId = request.StoreId,
            IsActive = true,
            Take = 100,
        })).Results
            .Where(x => x.IsActive)
            .OrderBy(x => x.Level)
            .ToList();

        if (tiers.Count == 0)
        {
            return [];
        }

        var currencyCode = !string.IsNullOrEmpty(request.CurrencyCode) ? request.CurrencyCode : store.DefaultCurrency;

        // The same context the catalog evaluates storefront prices with: the pipeline loads the user's and
        // the organization's customer groups.
        var baseContext = AbstractTypeFactory<PriceEvaluationContext>.TryCreateInstance();
        baseContext.Currency = currencyCode;
        baseContext.StoreId = request.StoreId;
        baseContext.CatalogId = store.Catalog;
        baseContext.CustomerId = request.UserId;
        baseContext.OrganizationId = request.OrganizationId;
        baseContext.Language = request.CultureName;
        baseContext.CertainDate = DateTime.UtcNow;
        baseContext.Quantity = 1;

        await pipeline.Execute(baseContext);

        var allTierGroups = tiers.Select(x => x.GetMemberGroup()).ToList();
        var result = new List<LoyaltyTierPrice>();

        foreach (var tier in tiers)
        {
            var context = baseContext.CloneTyped();
            context.ProductIds = productIds;
            context.Pricelists = null;
            context.PricelistIds = null;
            context.UserGroups = LoyaltyTierGroups.ForTier(baseContext.UserGroups, allTierGroups, tier.GetMemberGroup()).ToArray();

            var prices = await _pricingEvaluatorService.EvaluateProductPricesAsync(context);

            foreach (var productId in productIds)
            {
                var price = prices
                    .Where(x => x.ProductId == productId && x.Currency.EqualsIgnoreCase(currencyCode) && x.MinQuantity <= 1)
                    .OrderByDescending(x => x.MinQuantity)
                    .FirstOrDefault();

                if (price == null)
                {
                    continue;
                }

                result.Add(new LoyaltyTierPrice
                {
                    ProductId = productId,
                    Tier = tier,
                    CurrencyCode = currencyCode,
                    List = price.List,
                    Sale = price.Sale,
                });
            }
        }

        return result;
    }
}
