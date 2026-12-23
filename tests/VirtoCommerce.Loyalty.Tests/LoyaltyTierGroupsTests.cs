using VirtoCommerce.Loyalty.Core.Models.Tiers;
using Xunit;

namespace VirtoCommerce.Loyalty.Tests;

public class LoyaltyTierGroupsTests
{
    private static readonly string[] _tierGroups = ["Loyalty-Plata", "Loyalty-Oro", "Loyalty-Diamante"];

    [Fact]
    public void ForTier_ReplacesTheCurrentTierGroup_KeepsOtherGroups()
    {
        var result = LoyaltyTierGroups.ForTier(["Wholesale", "Loyalty-Plata"], _tierGroups, "Loyalty-Oro");

        Assert.Equal(["Wholesale", "Loyalty-Oro"], result);
    }

    [Fact]
    public void ForTier_AddsTheTierGroup_WhenTheHolderHasNoTier()
    {
        var result = LoyaltyTierGroups.ForTier(["Wholesale"], _tierGroups, "Loyalty-Plata");

        Assert.Equal(["Wholesale", "Loyalty-Plata"], result);
    }

    [Fact]
    public void ForTier_RemovesTierGroupsCaseInsensitively_AndDeduplicates()
    {
        var result = LoyaltyTierGroups.ForTier(["loyalty-oro", "Wholesale", "wholesale", null, ""], _tierGroups, "Loyalty-Diamante");

        Assert.Equal(["Wholesale", "Loyalty-Diamante"], result);
    }

    [Fact]
    public void ForTier_HandlesNullGroups()
    {
        Assert.Equal(["Loyalty-Oro"], LoyaltyTierGroups.ForTier(null, null, "Loyalty-Oro"));
    }
}
