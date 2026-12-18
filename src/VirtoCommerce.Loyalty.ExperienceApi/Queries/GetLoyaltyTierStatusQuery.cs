using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GraphQL;
using GraphQL.Types;
using Microsoft.AspNetCore.Authorization;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Loyalty.Core.Services;
using VirtoCommerce.Loyalty.ExperienceApi.Authorization;
using VirtoCommerce.Loyalty.ExperienceApi.Schemas;
using VirtoCommerce.Xapi.Core.BaseQueries;
using VirtoCommerce.Xapi.Core.Extensions;
using VirtoCommerce.Xapi.Core.Infrastructure;
using VirtoCommerce.Xapi.Core.Security.Authorization;

namespace VirtoCommerce.Loyalty.ExperienceApi.Queries;

public class GetLoyaltyTierStatusQuery : Query<LoyaltyTierStatus>, ILoyaltyQuery
{
    public string StoreId { get; set; }

    public string UserId { get; set; }

    public string OrganizationId { get; set; }

    public string CultureName { get; set; }

    public override IEnumerable<QueryArgument> GetArguments()
    {
        yield return Argument<NonNullGraphType<StringGraphType>>(nameof(StoreId));
        yield return Argument<StringGraphType>(nameof(CultureName));
    }

    public override void Map(IResolveFieldContext context)
    {
        StoreId = context.GetArgument<string>(nameof(StoreId));
        CultureName = context.GetArgument<string>(nameof(CultureName));
        UserId = context.GetCurrentUserId();
        OrganizationId = context.GetCurrentOrganizationId();
    }
}

public class GetLoyaltyTierStatusQueryBuilder(IAuthorizationService authorizationService)
    : QueryBuilder<GetLoyaltyTierStatusQuery, LoyaltyTierStatus, LoyaltyTierStatusType>(authorizationService)
{
    protected override string Name => "loyaltyTierStatus";

    protected override async Task BeforeMediatorSend(IResolveFieldContext<object> context, GetLoyaltyTierStatusQuery request)
    {
        if (!context.IsAuthenticated())
        {
            throw AuthorizationError.AnonymousAccessDenied();
        }

        await Authorize(context, request, new CanAccessLoyaltyAuthorizationRequirement());

        // Field resolvers read cultureName through GetArgumentOrValue to localize tier names.
        context.CopyArgumentsToUserContext();

        await base.BeforeMediatorSend(context, request);
    }
}

public class GetLoyaltyTierStatusQueryHandler(ILoyaltyTierEvaluationService tierEvaluationService)
    : IQueryHandler<GetLoyaltyTierStatusQuery, LoyaltyTierStatus>
{
    public async Task<LoyaltyTierStatus> Handle(GetLoyaltyTierStatusQuery request, CancellationToken cancellationToken)
    {
        var holder = await tierEvaluationService.ResolveHolderAsync(request.StoreId, request.UserId, request.OrganizationId);
        if (holder == null)
        {
            // Tiers are off for the store.
            return null;
        }

        return await tierEvaluationService.GetStatusAsync(holder);
    }
}
