using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Newtonsoft.Json;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Platform.Core.Common;
using VirtoCommerce.Platform.Core.Domain;
using VirtoCommerce.Platform.Data.Infrastructure;
using VirtoCommerce.Platform.Data.Model;

namespace VirtoCommerce.Loyalty.Data.Models;

public class LoyaltyTierEntity : AuditableEntity, IDataEntity<LoyaltyTierEntity, LoyaltyTier>
{
    [Required]
    [StringLength(DbContextBase.IdLength)]
    public string StoreId { get; set; }

    [Required]
    [StringLength(DbContextBase.Length128)]
    public string Code { get; set; }

    [Required]
    [StringLength(DbContextBase.Length256)]
    public string Name { get; set; }

    public ObservableCollection<LoyaltyTierLocalizedNameEntity> LocalizedNames { get; set; }
        = new NullCollection<LoyaltyTierLocalizedNameEntity>();

    public ObservableCollection<LoyaltyTierLocalizedDescriptionEntity> LocalizedDescriptions { get; set; }
        = new NullCollection<LoyaltyTierLocalizedDescriptionEntity>();

    public int Level { get; set; }

    [StringLength(DbContextBase.Length64)]
    public string Color { get; set; }

    [StringLength(DbContextBase.Length2048)]
    public string IconUrl { get; set; }

    public bool IsActive { get; set; }

    public bool IsManualOnly { get; set; }

    public decimal PointsMultiplier { get; set; }

    [StringLength(DbContextBase.Length128)]
    public string MemberGroup { get; set; }

    public string EntryRulesSerialized { get; set; }

    public string RetentionRulesSerialized { get; set; }

    public virtual LoyaltyTier ToModel(LoyaltyTier model)
    {
        model.Id = Id;
        model.CreatedBy = CreatedBy;
        model.CreatedDate = CreatedDate;
        model.ModifiedBy = ModifiedBy;
        model.ModifiedDate = ModifiedDate;

        model.StoreId = StoreId;
        model.Code = Code;
        model.Name = Name;
        model.Level = Level;
        model.Color = Color;
        model.IconUrl = IconUrl;
        model.IsActive = IsActive;
        model.IsManualOnly = IsManualOnly;
        model.PointsMultiplier = PointsMultiplier;
        model.MemberGroup = MemberGroup;

        model.EntryRules = Deserialize(EntryRulesSerialized);
        model.RetentionRules = Deserialize(RetentionRulesSerialized);

        if (LocalizedNames != null)
        {
            model.LocalizedName = new LocalizedString();
            foreach (var localizedName in LocalizedNames)
            {
                model.LocalizedName.SetValue(localizedName.LanguageCode, localizedName.Value);
            }
        }

        if (LocalizedDescriptions != null)
        {
            model.Description = new LocalizedString();
            foreach (var localizedDescription in LocalizedDescriptions)
            {
                model.Description.SetValue(localizedDescription.LanguageCode, localizedDescription.Value);
            }
        }

        return model;
    }

    public virtual LoyaltyTierEntity FromModel(LoyaltyTier model, PrimaryKeyResolvingMap pkMap)
    {
        pkMap.AddPair(model, this);

        Id = model.Id;
        CreatedBy = model.CreatedBy;
        CreatedDate = model.CreatedDate;
        ModifiedBy = model.ModifiedBy;
        ModifiedDate = model.ModifiedDate;

        StoreId = model.StoreId;
        Code = model.Code;
        Name = model.Name;
        Level = model.Level;
        Color = model.Color;
        IconUrl = model.IconUrl;
        IsActive = model.IsActive;
        IsManualOnly = model.IsManualOnly;
        PointsMultiplier = model.PointsMultiplier;
        MemberGroup = model.MemberGroup;

        EntryRulesSerialized = Serialize(model.EntryRules);
        RetentionRulesSerialized = Serialize(model.RetentionRules);

        if (model.LocalizedName != null)
        {
            LocalizedNames = new ObservableCollection<LoyaltyTierLocalizedNameEntity>(model.LocalizedName.Values
                .Select(x =>
                {
                    var entity = AbstractTypeFactory<LoyaltyTierLocalizedNameEntity>.TryCreateInstance();
                    entity.LanguageCode = x.Key;
                    entity.Value = x.Value;
                    return entity;
                }));
        }

        if (model.Description != null)
        {
            LocalizedDescriptions = new ObservableCollection<LoyaltyTierLocalizedDescriptionEntity>(model.Description.Values
                .Select(x =>
                {
                    var entity = AbstractTypeFactory<LoyaltyTierLocalizedDescriptionEntity>.TryCreateInstance();
                    entity.LanguageCode = x.Key;
                    entity.Value = x.Value;
                    return entity;
                }));
        }

        return this;
    }

    public virtual void Patch(LoyaltyTierEntity target)
    {
        target.StoreId = StoreId;
        target.Code = Code;
        target.Name = Name;
        target.Level = Level;
        target.Color = Color;
        target.IconUrl = IconUrl;
        target.IsActive = IsActive;
        target.IsManualOnly = IsManualOnly;
        target.PointsMultiplier = PointsMultiplier;
        target.MemberGroup = MemberGroup;
        target.EntryRulesSerialized = EntryRulesSerialized;
        target.RetentionRulesSerialized = RetentionRulesSerialized;

        if (!LocalizedNames.IsNullCollection())
        {
            var comparer = AnonymousComparer.Create((LoyaltyTierLocalizedNameEntity x) => $"{x.Value}-{x.LanguageCode}");
            LocalizedNames.Patch(target.LocalizedNames, comparer, (sourceValue, targetValue) => { });
        }

        if (!LocalizedDescriptions.IsNullCollection())
        {
            var comparer = AnonymousComparer.Create((LoyaltyTierLocalizedDescriptionEntity x) => $"{x.Value}-{x.LanguageCode}");
            LocalizedDescriptions.Patch(target.LocalizedDescriptions, comparer, (sourceValue, targetValue) => { });
        }
    }

    private static string Serialize(LoyaltyTierRuleSet ruleSet)
    {
        return ruleSet == null ? null : JsonConvert.SerializeObject(ruleSet);
    }

    private static LoyaltyTierRuleSet Deserialize(string value)
    {
        return value.IsNullOrEmpty() ? new LoyaltyTierRuleSet() : JsonConvert.DeserializeObject<LoyaltyTierRuleSet>(value);
    }
}

public class LoyaltyTierLocalizedNameEntity : LocalizedStringEntity<LoyaltyTierEntity>;

public class LoyaltyTierLocalizedDescriptionEntity : LocalizedStringEntity<LoyaltyTierEntity>;
