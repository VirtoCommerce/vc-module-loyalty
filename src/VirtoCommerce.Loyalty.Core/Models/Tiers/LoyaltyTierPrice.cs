namespace VirtoCommerce.Loyalty.Core.Models.Tiers;

/// <summary>
/// The price of one product for a holder in a given tier: what the store's price lists give when the
/// holder's tier customer group is that tier's group.
/// </summary>
public class LoyaltyTierPrice
{
    public string ProductId { get; set; }

    public LoyaltyTier Tier { get; set; }

    public string CurrencyCode { get; set; }

    public decimal List { get; set; }

    public decimal? Sale { get; set; }

    public decimal Actual => Sale is > 0 && Sale < List ? Sale.Value : List;
}
