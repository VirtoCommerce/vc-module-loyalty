using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VirtoCommerce.Loyalty.Core;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Loyalty.Core.Services;
using VirtoCommerce.Platform.Core.Common;
using Permissions = VirtoCommerce.Loyalty.Core.ModuleConstants.Security.Permissions;

namespace VirtoCommerce.Loyalty.Web.Controllers.Api;

[Authorize]
[Route("api/loyalty-tiers")]
public class LoyaltyTierController(
    ILoyaltyTierService tierService,
    ILoyaltyTierSearchService tierSearchService,
    ILoyaltyTierAssignmentSearchService assignmentSearchService,
    ILoyaltyTierHistorySearchService historySearchService,
    ILoyaltyTierEvaluationService evaluationService)
    : Controller
{
    [HttpPost("search")]
    [Authorize(Permissions.Read)]
    public async Task<ActionResult<LoyaltyTierSearchResult>> Search([FromBody] LoyaltyTierSearchCriteria criteria)
    {
        return Ok(await tierSearchService.SearchNoCloneAsync(criteria));
    }

    [HttpGet("{id}")]
    [Authorize(Permissions.Read)]
    public async Task<ActionResult<LoyaltyTier>> Get([FromRoute] string id)
    {
        return Ok(await tierService.GetNoCloneAsync(id));
    }

    [HttpGet("new")]
    [Authorize(Permissions.Create)]
    public ActionResult<LoyaltyTier> GetNew([FromQuery] string storeId)
    {
        var result = AbstractTypeFactory<LoyaltyTier>.TryCreateInstance();
        result.StoreId = storeId;
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Permissions.Create)]
    public Task<ActionResult<LoyaltyTier>> Create([FromBody] LoyaltyTier model)
    {
        model.Id = null;
        return Update(model);
    }

    [HttpPut]
    [Authorize(Permissions.Update)]
    public async Task<ActionResult<LoyaltyTier>> Update([FromBody] LoyaltyTier model)
    {
        var errors = await ValidateAsync(model);
        if (errors.Count > 0)
        {
            return BadRequest(errors);
        }

        await tierService.SaveChangesAsync([model]);
        return Ok(model);
    }

    [HttpDelete]
    [Authorize(Permissions.Delete)]
    [ProducesResponseType(typeof(void), StatusCodes.Status204NoContent)]
    public async Task<ActionResult> Delete([FromQuery] string[] ids)
    {
        var criteria = AbstractTypeFactory<LoyaltyTierAssignmentSearchCriteria>.TryCreateInstance();
        foreach (var id in ids)
        {
            criteria.TierId = id;
            criteria.Take = 0;
            if ((await assignmentSearchService.SearchNoCloneAsync(criteria)).TotalCount > 0)
            {
                return BadRequest(new[] { $"Tier '{id}' is held by customers. Reassign them or deactivate the tier instead." });
            }
        }

        await tierService.DeleteAsync(ids);
        return NoContent();
    }

    [HttpPost("assignments/search")]
    [Authorize(Permissions.Read)]
    public async Task<ActionResult<LoyaltyTierAssignmentSearchResult>> SearchAssignments([FromBody] LoyaltyTierAssignmentSearchCriteria criteria)
    {
        return Ok(await assignmentSearchService.SearchNoCloneAsync(criteria));
    }

    [HttpPost("assignments")]
    [Authorize(Permissions.Update)]
    public async Task<ActionResult<LoyaltyTierAssignment>> Assign([FromBody] LoyaltyTierManualAssignRequest request)
    {
        try
        {
            return Ok(await evaluationService.AssignManuallyAsync(request));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new[] { ex.Message });
        }
    }

    [HttpPost("assignments/lock")]
    [Authorize(Permissions.Update)]
    public async Task<ActionResult<LoyaltyTierAssignment>> SetLock([FromBody] LoyaltyTierLockRequest request)
    {
        try
        {
            return Ok(await evaluationService.SetLockAsync(request));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new[] { ex.Message });
        }
    }

    [HttpPost("history/search")]
    [Authorize(Permissions.Read)]
    public async Task<ActionResult<LoyaltyTierHistorySearchResult>> SearchHistory([FromBody] LoyaltyTierHistorySearchCriteria criteria)
    {
        return Ok(await historySearchService.SearchNoCloneAsync(criteria));
    }

    [HttpGet("status")]
    [Authorize(Permissions.Read)]
    public async Task<ActionResult<LoyaltyTierStatus>> GetStatus([FromQuery] string storeId, [FromQuery] string holderType, [FromQuery] string holderId)
    {
        var holder = new LoyaltyTierHolder { StoreId = storeId, HolderType = holderType, HolderId = holderId };
        return Ok(await evaluationService.GetStatusAsync(holder));
    }

    /// <summary>
    /// Evaluates a store's holders now. With dryRun, returns what would change and writes nothing.
    /// </summary>
    [HttpPost("evaluate")]
    [Authorize(Permissions.Update)]
    public async Task<ActionResult<IList<LoyaltyTierChange>>> Evaluate([FromBody] LoyaltyTierEvaluationRequest request)
    {
        return Ok(await evaluationService.EvaluateStoreAsync(request));
    }

    private async Task<IList<string>> ValidateAsync(LoyaltyTier model)
    {
        var errors = new List<string>();

        errors.AddRange(ValidateFields(model));
        errors.AddRange(ValidateRules(model));

        if (errors.Count == 0)
        {
            errors.AddRange(await ValidateUniquenessAsync(model));
        }

        return errors;
    }

    private static IEnumerable<string> ValidateFields(LoyaltyTier model)
    {
        if (model.StoreId.IsNullOrEmpty())
        {
            yield return "Store is required.";
        }

        if (model.Code.IsNullOrEmpty())
        {
            yield return "Code is required.";
        }

        if (model.Name.IsNullOrEmpty())
        {
            yield return "Name is required.";
        }

        if (model.Level < 1)
        {
            yield return "Level must be 1 or more.";
        }

        if (model.PointsMultiplier <= 0)
        {
            yield return "Points multiplier must be greater than 0.";
        }
    }

    private static IEnumerable<string> ValidateRules(LoyaltyTier model)
    {
        foreach (var rule in new[] { model.EntryRules, model.RetentionRules }.Where(x => x != null).SelectMany(x => x.Rules ?? []))
        {
            if (!ModuleConstants.LoyaltyTiers.Metrics.All.Contains(rule.Metric))
            {
                yield return $"Unknown metric '{rule.Metric}'.";
            }

            if (rule.Value < 0)
            {
                yield return $"Rule value for '{rule.Metric}' must not be negative.";
            }
        }

        foreach (var period in new[] { model.EntryRules?.Period, model.RetentionRules?.Period }
            .Where(x => x != null && !ModuleConstants.LoyaltyTiers.PeriodTypes.All.Contains(x.Type)))
        {
            yield return $"Unknown period type '{period.Type}'.";
        }
    }

    private async Task<IList<string>> ValidateUniquenessAsync(LoyaltyTier model)
    {
        var errors = new List<string>();

        var criteria = AbstractTypeFactory<LoyaltyTierSearchCriteria>.TryCreateInstance();
        criteria.StoreId = model.StoreId;
        criteria.Take = ModuleConstants.LoyaltyTiers.PageSize;
        var siblings = (await tierSearchService.SearchNoCloneAsync(criteria)).Results.Where(x => x.Id != model.Id).ToList();

        if (siblings.Any(x => x.Code.EqualsIgnoreCase(model.Code)))
        {
            errors.Add($"Code '{model.Code}' is already used in this store.");
        }

        if (siblings.Any(x => x.Level == model.Level))
        {
            errors.Add($"Level {model.Level} is already used in this store.");
        }

        return errors;
    }
}
