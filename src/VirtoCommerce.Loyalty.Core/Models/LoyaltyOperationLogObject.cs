namespace VirtoCommerce.Loyalty.Core.Models;

public class LoyaltyOperationLogObject
{
    public string Type { get; set; }

    public string OrderId { get; set; }

    public string OrderNumber { get; set; }

    public decimal? OrderTotal { get; set; }

    public string OrderCurrency { get; set; }

    /// <summary>
    /// The mission a "Mission" reward was earned for.
    /// </summary>
    public LoyaltyMission Mission { get; set; }
}
