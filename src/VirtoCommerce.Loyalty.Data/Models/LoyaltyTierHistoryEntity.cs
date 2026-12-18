using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Platform.Core.Common;
using VirtoCommerce.Platform.Core.Domain;
using VirtoCommerce.Platform.Data.Infrastructure;

namespace VirtoCommerce.Loyalty.Data.Models;

public class LoyaltyTierHistoryEntity : AuditableEntity, IDataEntity<LoyaltyTierHistoryEntity, LoyaltyTierHistory>
{
    [Required]
    [StringLength(DbContextBase.IdLength)]
    public string StoreId { get; set; }

    [Required]
    [StringLength(DbContextBase.Length64)]
    public string HolderType { get; set; }

    [Required]
    [StringLength(DbContextBase.IdLength)]
    public string HolderId { get; set; }

    [StringLength(DbContextBase.IdLength)]
    public string FromTierId { get; set; }

    [StringLength(DbContextBase.IdLength)]
    public string ToTierId { get; set; }

    [Required]
    [StringLength(DbContextBase.Length64)]
    public string ChangeType { get; set; }

    [StringLength(DbContextBase.Length1024)]
    public string Reason { get; set; }

    public string MetricsSerialized { get; set; }

    public virtual LoyaltyTierHistory ToModel(LoyaltyTierHistory model)
    {
        model.Id = Id;
        model.CreatedBy = CreatedBy;
        model.CreatedDate = CreatedDate;
        model.ModifiedBy = ModifiedBy;
        model.ModifiedDate = ModifiedDate;

        model.StoreId = StoreId;
        model.HolderType = HolderType;
        model.HolderId = HolderId;
        model.FromTierId = FromTierId;
        model.ToTierId = ToTierId;
        model.ChangeType = ChangeType;
        model.Reason = Reason;
        model.Metrics = MetricsSerialized.IsNullOrEmpty() ? null : JsonConvert.DeserializeObject<LoyaltyTierMetrics>(MetricsSerialized);

        return model;
    }

    public virtual LoyaltyTierHistoryEntity FromModel(LoyaltyTierHistory model, PrimaryKeyResolvingMap pkMap)
    {
        pkMap.AddPair(model, this);

        Id = model.Id;
        CreatedBy = model.CreatedBy;
        CreatedDate = model.CreatedDate;
        ModifiedBy = model.ModifiedBy;
        ModifiedDate = model.ModifiedDate;

        StoreId = model.StoreId;
        HolderType = model.HolderType;
        HolderId = model.HolderId;
        FromTierId = model.FromTierId;
        ToTierId = model.ToTierId;
        ChangeType = model.ChangeType;
        Reason = model.Reason;
        MetricsSerialized = model.Metrics == null ? null : JsonConvert.SerializeObject(model.Metrics);

        return this;
    }

    // History is append-only.
    public virtual void Patch(LoyaltyTierHistoryEntity target)
    {
        target.Reason = Reason;
    }
}
