using System;
using System.ComponentModel.DataAnnotations;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Platform.Core.Common;
using VirtoCommerce.Platform.Core.Domain;
using VirtoCommerce.Platform.Data.Infrastructure;

namespace VirtoCommerce.Loyalty.Data.Models;

public class LoyaltyTierAssignmentEntity : AuditableEntity, IDataEntity<LoyaltyTierAssignmentEntity, LoyaltyTierAssignment>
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

    [StringLength(DbContextBase.Length512)]
    public string HolderName { get; set; }

    [Required]
    [StringLength(DbContextBase.IdLength)]
    public string TierId { get; set; }

    public LoyaltyTierEntity Tier { get; set; }

    public DateTime AssignedDate { get; set; }

    public DateTime? ReviewDate { get; set; }

    public DateTime? GraceUntil { get; set; }

    public bool IsLocked { get; set; }

    [StringLength(DbContextBase.Length1024)]
    public string LockReason { get; set; }

    [StringLength(DbContextBase.Length64)]
    public string Source { get; set; }

    public virtual LoyaltyTierAssignment ToModel(LoyaltyTierAssignment model)
    {
        model.Id = Id;
        model.CreatedBy = CreatedBy;
        model.CreatedDate = CreatedDate;
        model.ModifiedBy = ModifiedBy;
        model.ModifiedDate = ModifiedDate;

        model.StoreId = StoreId;
        model.HolderType = HolderType;
        model.HolderId = HolderId;
        model.HolderName = HolderName;
        model.TierId = TierId;
        model.AssignedDate = AssignedDate;
        model.ReviewDate = ReviewDate;
        model.GraceUntil = GraceUntil;
        model.IsLocked = IsLocked;
        model.LockReason = LockReason;
        model.Source = Source;

        return model;
    }

    public virtual LoyaltyTierAssignmentEntity FromModel(LoyaltyTierAssignment model, PrimaryKeyResolvingMap pkMap)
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
        HolderName = model.HolderName;
        TierId = model.TierId;
        AssignedDate = model.AssignedDate;
        ReviewDate = model.ReviewDate;
        GraceUntil = model.GraceUntil;
        IsLocked = model.IsLocked;
        LockReason = model.LockReason;
        Source = model.Source;

        return this;
    }

    public virtual void Patch(LoyaltyTierAssignmentEntity target)
    {
        target.StoreId = StoreId;
        target.HolderType = HolderType;
        target.HolderId = HolderId;
        target.HolderName = HolderName;
        target.TierId = TierId;
        target.AssignedDate = AssignedDate;
        target.ReviewDate = ReviewDate;
        target.GraceUntil = GraceUntil;
        target.IsLocked = IsLocked;
        target.LockReason = LockReason;
        target.Source = Source;
    }
}
