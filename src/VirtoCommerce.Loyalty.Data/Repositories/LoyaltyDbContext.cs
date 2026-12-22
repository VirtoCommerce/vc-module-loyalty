using System.Reflection;
using Microsoft.EntityFrameworkCore;
using VirtoCommerce.Loyalty.Data.Models;
using VirtoCommerce.Platform.Data.Extensions;
using VirtoCommerce.Platform.Data.Infrastructure;

namespace VirtoCommerce.Loyalty.Data.Repositories;

public class LoyaltyDbContext : DbContextBase
{
    private const int DecimalPrecision = 18;
    private const int DecimalScale = 4;
    private const int FactorScale = 2;

    public LoyaltyDbContext(DbContextOptions<LoyaltyDbContext> options)
        : base(options)
    {
    }

    protected LoyaltyDbContext(DbContextOptions options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<LoyaltyProgramEntity>().ToTable("LoyaltyProgram").HasKey(x => x.Id);
        modelBuilder.Entity<LoyaltyProgramEntity>().Property(x => x.Id).HasMaxLength(IdLength).ValueGeneratedOnAdd();

        modelBuilder.Entity<LoyaltyProgramLocalizedNameEntity>().ToEntityTable("LoyaltyProgramLocalizedName");
        modelBuilder.Entity<LoyaltyProgramLocalizedNameEntity>().HasOne(x => x.ParentEntity).WithMany(x => x.LocalizedNames)
            .HasForeignKey(x => x.ParentEntityId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        modelBuilder.Entity<LoyaltyProgramLocalizedNameEntity>()
            .HasIndex(x => new { x.LanguageCode, x.ParentEntityId }).IsUnique()
            .HasDatabaseName("IX_LoyaltyProgramLocalizedName_LanguageCode_ParentEntityId");

        modelBuilder.Entity<LoyaltyBalanceOperationLogEntity>().ToTable("LoyaltyBalanceOperationLog").HasKey(x => x.Id);
        modelBuilder.Entity<LoyaltyBalanceOperationLogEntity>().Property(x => x.Id).HasMaxLength(IdLength).ValueGeneratedOnAdd();
        modelBuilder.Entity<LoyaltyBalanceOperationLogEntity>().Property(x => x.Amount).HasColumnType("decimal").HasPrecision(DecimalPrecision, DecimalScale);
        modelBuilder.Entity<LoyaltyBalanceOperationLogEntity>().Property(x => x.Balance).HasColumnType("decimal").HasPrecision(DecimalPrecision, DecimalScale);
        modelBuilder.Entity<LoyaltyBalanceOperationLogEntity>()
             .HasIndex(x => new { x.ObjectId, x.ObjectType, x.OperationType }).IsUnique()
             .HasDatabaseName("IX_LoyaltyBalanceOperationLog_ObjectId_ObjectType_OperationType");
        modelBuilder.Entity<LoyaltyBalanceOperationLogEntity>()
             .HasIndex(x => new { x.SourceType, x.SourceId })
             .HasDatabaseName("IX_LoyaltyBalanceOperationLog_SourceType_SourceId");

        modelBuilder.Entity<LoyaltyProgramProductFactorEntity>().ToTable("LoyaltyProgramProductFactor").HasKey(x => x.Id);
        modelBuilder.Entity<LoyaltyProgramProductFactorEntity>().Property(x => x.Id).HasMaxLength(IdLength).ValueGeneratedOnAdd();
        modelBuilder.Entity<LoyaltyProgramProductFactorEntity>().HasOne(x => x.LoyaltyProgram).WithMany()
            .HasForeignKey(x => x.LoyaltyProgramId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        modelBuilder.Entity<LoyaltyProgramProductFactorEntity>().Property(x => x.Factor).HasPrecision(DecimalPrecision, FactorScale);
        modelBuilder.Entity<LoyaltyProgramProductFactorEntity>()
            .HasIndex(x => new { x.LoyaltyProgramId, x.ProductId }).IsUnique()
            .HasDatabaseName("IX_LoyaltyProgramProductFactor_LoyaltyProgramId_ProductId");

        modelBuilder.Entity<LoyaltyMissionEntity>().ToTable("LoyaltyMission").HasKey(x => x.Id);
        modelBuilder.Entity<LoyaltyMissionEntity>().Property(x => x.Id).HasMaxLength(IdLength).ValueGeneratedOnAdd();

        modelBuilder.Entity<LoyaltyMissionLocalizedNameEntity>().ToEntityTable("LoyaltyMissionLocalizedName");
        modelBuilder.Entity<LoyaltyMissionLocalizedNameEntity>().HasOne(x => x.ParentEntity).WithMany(x => x.LocalizedNames)
            .HasForeignKey(x => x.ParentEntityId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        modelBuilder.Entity<LoyaltyMissionLocalizedNameEntity>()
            .HasIndex(x => new { x.LanguageCode, x.ParentEntityId }).IsUnique()
            .HasDatabaseName("IX_LoyaltyMissionLocalizedName_LanguageCode_ParentEntityId");

        modelBuilder.Entity<LoyaltyMissionLocalizedDescriptionEntity>().ToEntityTable("LoyaltyMissionLocalizedDescription");
        modelBuilder.Entity<LoyaltyMissionLocalizedDescriptionEntity>().HasOne(x => x.ParentEntity).WithMany(x => x.LocalizedDescriptions)
            .HasForeignKey(x => x.ParentEntityId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        modelBuilder.Entity<LoyaltyMissionLocalizedDescriptionEntity>()
            .HasIndex(x => new { x.LanguageCode, x.ParentEntityId }).IsUnique()
            .HasDatabaseName("IX_LoyaltyMissionLocalizedDescription_LanguageCode_ParentEntityId");

        modelBuilder.Entity<LoyaltyMissionGoalItemEntity>().ToTable("LoyaltyMissionGoalItem").HasKey(x => x.Id);
        modelBuilder.Entity<LoyaltyMissionGoalItemEntity>().Property(x => x.Id).HasMaxLength(IdLength).ValueGeneratedOnAdd();
        modelBuilder.Entity<LoyaltyMissionGoalItemEntity>().HasOne(x => x.Mission).WithMany()
            .HasForeignKey(x => x.MissionId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        modelBuilder.Entity<LoyaltyMissionGoalItemEntity>()
            .HasIndex(x => new { x.MissionId, x.ProductId }).IsUnique()
            .HasDatabaseName("IX_LoyaltyMissionGoalItem_MissionId_ProductId");

        modelBuilder.Entity<LoyaltyMissionProgressEntity>().ToTable("LoyaltyMissionProgress").HasKey(x => x.Id);
        modelBuilder.Entity<LoyaltyMissionProgressEntity>().Property(x => x.Id).HasMaxLength(IdLength).ValueGeneratedOnAdd();
        modelBuilder.Entity<LoyaltyMissionProgressEntity>().HasOne(x => x.Mission).WithMany()
            .HasForeignKey(x => x.MissionId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        modelBuilder.Entity<LoyaltyMissionProgressEntity>().Property(x => x.CurrentValue).HasColumnType("decimal").HasPrecision(DecimalPrecision, DecimalScale);
        modelBuilder.Entity<LoyaltyMissionProgressEntity>().Property(x => x.TargetValue).HasColumnType("decimal").HasPrecision(DecimalPrecision, DecimalScale);
        modelBuilder.Entity<LoyaltyMissionProgressEntity>().Property(x => x.Percentage).HasColumnType("decimal").HasPrecision(DecimalPrecision, DecimalScale);
        modelBuilder.Entity<LoyaltyMissionProgressEntity>()
            .HasIndex(x => new { x.MissionId, x.OwnerId, x.PeriodStart }).IsUnique()
            .HasDatabaseName("IX_LoyaltyMissionProgress_MissionId_OwnerId_PeriodStart");

        modelBuilder.Entity<LoyaltyMissionProgressItemEntity>().ToTable("LoyaltyMissionProgressItem").HasKey(x => x.Id);
        modelBuilder.Entity<LoyaltyMissionProgressItemEntity>().Property(x => x.Id).HasMaxLength(IdLength).ValueGeneratedOnAdd();
        modelBuilder.Entity<LoyaltyMissionProgressItemEntity>().HasOne(x => x.MissionProgress).WithMany(x => x.Items)
            .HasForeignKey(x => x.MissionProgressId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        modelBuilder.Entity<LoyaltyMissionProgressItemEntity>()
            .HasIndex(x => new { x.MissionProgressId, x.ProductId }).IsUnique()
            .HasDatabaseName("IX_LoyaltyMissionProgressItem_MissionProgressId_ProductId");

        modelBuilder.Entity<LoyaltyMissionTransactionEntity>().ToTable("LoyaltyMissionTransaction").HasKey(x => x.Id);
        modelBuilder.Entity<LoyaltyMissionTransactionEntity>().Property(x => x.Id).HasMaxLength(IdLength).ValueGeneratedOnAdd();
        // Mission->Transaction is intentionally non-cascading: Transaction is cascade-deleted transitively via
        // Mission->Progress->Transaction below. A direct cascade here too would give SQL Server two competing
        // cascade paths to the same table (rejected at migration time), and - even where that's not rejected -
        // would race two independently-triggered cascades against the Restrict/NoAction FK on the other path.
        modelBuilder.Entity<LoyaltyMissionTransactionEntity>().HasOne(x => x.Mission).WithMany()
            .HasForeignKey(x => x.MissionId).OnDelete(DeleteBehavior.Restrict).IsRequired();
        modelBuilder.Entity<LoyaltyMissionTransactionEntity>().Property(x => x.ContributionValue).HasColumnType("decimal").HasPrecision(DecimalPrecision, DecimalScale);
        modelBuilder.Entity<LoyaltyMissionTransactionEntity>()
            .HasIndex(x => new { x.MissionId, x.ObjectId, x.UserId }).IsUnique()
            .HasDatabaseName("IX_LoyaltyMissionTransaction_MissionId_ObjectId_UserId");
        modelBuilder.Entity<LoyaltyMissionTransactionEntity>().HasOne(x => x.MissionProgress).WithMany(x => x.Transactions)
            .HasForeignKey(x => x.MissionProgressId).OnDelete(DeleteBehavior.Cascade).IsRequired();

        modelBuilder.Entity<LoyaltyTierEntity>().ToTable("LoyaltyTier").HasKey(x => x.Id);
        modelBuilder.Entity<LoyaltyTierEntity>().Property(x => x.Id).HasMaxLength(IdLength).ValueGeneratedOnAdd();
        modelBuilder.Entity<LoyaltyTierEntity>().Property(x => x.PointsMultiplier).HasColumnType("decimal").HasPrecision(DecimalPrecision, DecimalScale);
        modelBuilder.Entity<LoyaltyTierEntity>()
            .HasIndex(x => new { x.StoreId, x.Code }).IsUnique()
            .HasDatabaseName("IX_LoyaltyTier_StoreId_Code");

        modelBuilder.Entity<LoyaltyTierLocalizedNameEntity>().ToEntityTable("LoyaltyTierLocalizedName");
        modelBuilder.Entity<LoyaltyTierLocalizedNameEntity>().HasOne(x => x.ParentEntity).WithMany(x => x.LocalizedNames)
            .HasForeignKey(x => x.ParentEntityId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        modelBuilder.Entity<LoyaltyTierLocalizedNameEntity>()
            .HasIndex(x => new { x.LanguageCode, x.ParentEntityId }).IsUnique()
            .HasDatabaseName("IX_LoyaltyTierLocalizedName_LanguageCode_ParentEntityId");

        modelBuilder.Entity<LoyaltyTierLocalizedDescriptionEntity>().ToEntityTable("LoyaltyTierLocalizedDescription");
        modelBuilder.Entity<LoyaltyTierLocalizedDescriptionEntity>().HasOne(x => x.ParentEntity).WithMany(x => x.LocalizedDescriptions)
            .HasForeignKey(x => x.ParentEntityId).OnDelete(DeleteBehavior.Cascade).IsRequired();
        modelBuilder.Entity<LoyaltyTierLocalizedDescriptionEntity>()
            .HasIndex(x => new { x.LanguageCode, x.ParentEntityId }).IsUnique()
            .HasDatabaseName("IX_LoyaltyTierLocalizedDescription_LanguageCode_ParentEntityId");

        modelBuilder.Entity<LoyaltyTierAssignmentEntity>().ToTable("LoyaltyTierAssignment").HasKey(x => x.Id);
        modelBuilder.Entity<LoyaltyTierAssignmentEntity>().Property(x => x.Id).HasMaxLength(IdLength).ValueGeneratedOnAdd();
        // A tier that holders still hold cannot be deleted: the delete fails instead of silently dropping assignments.
        modelBuilder.Entity<LoyaltyTierAssignmentEntity>().HasOne(x => x.Tier).WithMany()
            .HasForeignKey(x => x.TierId).OnDelete(DeleteBehavior.Restrict).IsRequired();
        modelBuilder.Entity<LoyaltyTierAssignmentEntity>()
            .HasIndex(x => new { x.StoreId, x.HolderType, x.HolderId }).IsUnique()
            .HasDatabaseName("IX_LoyaltyTierAssignment_StoreId_HolderType_HolderId");

        modelBuilder.Entity<LoyaltyTierHistoryEntity>().ToTable("LoyaltyTierHistory").HasKey(x => x.Id);
        modelBuilder.Entity<LoyaltyTierHistoryEntity>().Property(x => x.Id).HasMaxLength(IdLength).ValueGeneratedOnAdd();
        modelBuilder.Entity<LoyaltyTierHistoryEntity>()
            .HasIndex(x => new { x.StoreId, x.HolderType, x.HolderId, x.CreatedDate })
            .HasDatabaseName("IX_LoyaltyTierHistory_StoreId_HolderType_HolderId_CreatedDate");

        switch (Database.ProviderName)
        {
            case "Pomelo.EntityFrameworkCore.MySql":
                modelBuilder.ApplyConfigurationsFromAssembly(Assembly.Load("VirtoCommerce.Loyalty.Data.MySql"));
                break;
            case "Npgsql.EntityFrameworkCore.PostgreSQL":
                modelBuilder.ApplyConfigurationsFromAssembly(Assembly.Load("VirtoCommerce.Loyalty.Data.PostgreSql"));
                break;
            case "Microsoft.EntityFrameworkCore.SqlServer":
                modelBuilder.ApplyConfigurationsFromAssembly(Assembly.Load("VirtoCommerce.Loyalty.Data.SqlServer"));
                break;
        }
    }
}
