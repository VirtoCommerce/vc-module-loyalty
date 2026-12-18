using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtoCommerce.Loyalty.Data.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class AddLoyaltyTiers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LoyaltyTier",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    StoreId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Code = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Level = table.Column<int>(type: "integer", nullable: false),
                    Color = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    IconUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsManualOnly = table.Column<bool>(type: "boolean", nullable: false),
                    PointsMultiplier = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    MemberGroup = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    EntryRulesSerialized = table.Column<string>(type: "text", nullable: true),
                    RetentionRulesSerialized = table.Column<string>(type: "text", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyaltyTier", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LoyaltyTierHistory",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    StoreId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    HolderType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    HolderId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    FromTierId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ToTierId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ChangeType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Reason = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    MetricsSerialized = table.Column<string>(type: "text", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyaltyTierHistory", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LoyaltyTierAssignment",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    StoreId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    HolderType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    HolderId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    HolderName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    TierId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    AssignedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReviewDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    GraceUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsLocked = table.Column<bool>(type: "boolean", nullable: false),
                    LockReason = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    Source = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyaltyTierAssignment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoyaltyTierAssignment_LoyaltyTier_TierId",
                        column: x => x.TierId,
                        principalTable: "LoyaltyTier",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LoyaltyTierLocalizedDescription",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    LanguageCode = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Value = table.Column<string>(type: "text", nullable: false),
                    ParentEntityId = table.Column<string>(type: "character varying(128)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyaltyTierLocalizedDescription", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoyaltyTierLocalizedDescription_LoyaltyTier_ParentEntityId",
                        column: x => x.ParentEntityId,
                        principalTable: "LoyaltyTier",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LoyaltyTierLocalizedName",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    LanguageCode = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Value = table.Column<string>(type: "text", nullable: false),
                    ParentEntityId = table.Column<string>(type: "character varying(128)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyaltyTierLocalizedName", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoyaltyTierLocalizedName_LoyaltyTier_ParentEntityId",
                        column: x => x.ParentEntityId,
                        principalTable: "LoyaltyTier",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyTier_StoreId_Code",
                table: "LoyaltyTier",
                columns: new[] { "StoreId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyTierAssignment_StoreId_HolderType_HolderId",
                table: "LoyaltyTierAssignment",
                columns: new[] { "StoreId", "HolderType", "HolderId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyTierAssignment_TierId",
                table: "LoyaltyTierAssignment",
                column: "TierId");

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyTierHistory_StoreId_HolderType_HolderId_CreatedDate",
                table: "LoyaltyTierHistory",
                columns: new[] { "StoreId", "HolderType", "HolderId", "CreatedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyTierLocalizedDescription_LanguageCode_ParentEntityId",
                table: "LoyaltyTierLocalizedDescription",
                columns: new[] { "LanguageCode", "ParentEntityId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyTierLocalizedDescription_ParentEntityId",
                table: "LoyaltyTierLocalizedDescription",
                column: "ParentEntityId");

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyTierLocalizedName_LanguageCode_ParentEntityId",
                table: "LoyaltyTierLocalizedName",
                columns: new[] { "LanguageCode", "ParentEntityId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyTierLocalizedName_ParentEntityId",
                table: "LoyaltyTierLocalizedName",
                column: "ParentEntityId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LoyaltyTierAssignment");

            migrationBuilder.DropTable(
                name: "LoyaltyTierHistory");

            migrationBuilder.DropTable(
                name: "LoyaltyTierLocalizedDescription");

            migrationBuilder.DropTable(
                name: "LoyaltyTierLocalizedName");

            migrationBuilder.DropTable(
                name: "LoyaltyTier");
        }
    }
}
