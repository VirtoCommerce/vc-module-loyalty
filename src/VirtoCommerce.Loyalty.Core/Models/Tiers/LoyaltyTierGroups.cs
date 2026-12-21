using System;
using System.Collections.Generic;
using System.Linq;

namespace VirtoCommerce.Loyalty.Core.Models.Tiers;

public static class LoyaltyTierGroups
{
    /// <summary>
    /// The customer groups a holder would have in <paramref name="tierGroup"/>: every tier group is taken
    /// out of <paramref name="userGroups"/>, the other groups are kept, and the target tier's group is added.
    /// </summary>
    public static IList<string> ForTier(IEnumerable<string> userGroups, IEnumerable<string> allTierGroups, string tierGroup)
    {
        var tierGroups = new HashSet<string>(allTierGroups ?? [], StringComparer.OrdinalIgnoreCase);

        var result = (userGroups ?? [])
            .Where(x => !string.IsNullOrEmpty(x) && !tierGroups.Contains(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (!string.IsNullOrEmpty(tierGroup))
        {
            result.Add(tierGroup);
        }

        return result;
    }
}
