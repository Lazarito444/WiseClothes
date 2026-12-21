using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WiseClothes.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221185603_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "GenerationUsageEvents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                OutfitId = table.Column<Guid>(type: "uuid", nullable: false),
                CountedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GenerationUsageEvents", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "InviteCodes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                CodeHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                MaxUses = table.Column<int>(type: "integer", nullable: false),
                UseCount = table.Column<int>(type: "integer", nullable: false),
                ExpiresAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InviteCodes", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ScanJobs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                ClosetItemId = table.Column<Guid>(type: "uuid", nullable: true),
                Status = table.Column<string>(type: "text", nullable: false),
                ErrorCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                Attempts = table.Column<int>(type: "integer", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ScanJobs", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ScanUsageEvents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                ClosetItemId = table.Column<Guid>(type: "uuid", nullable: true),
                CountedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ScanUsageEvents", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                DisplayName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                PasswordHash = table.Column<string>(type: "text", nullable: false),
                Locale = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                TimeZoneId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                PreferredCityId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                TemperatureUnit = table.Column<string>(type: "text", nullable: false),
                DefaultSizeSystem = table.Column<string>(type: "text", nullable: false),
                SubscriptionTier = table.Column<string>(type: "text", nullable: false),
                PremiumExpiresAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ClosetItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Category = table.Column<string>(type: "text", nullable: false),
                Color = table.Column<string>(type: "text", nullable: false),
                Pattern = table.Column<string>(type: "text", nullable: false),
                Season = table.Column<string>(type: "text", nullable: false),
                Occasions = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                Fit = table.Column<string>(type: "text", nullable: false),
                SizeLabel = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                SizeSystem = table.Column<string>(type: "text", nullable: false),
                Brand = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                Notes = table.Column<string>(type: "text", nullable: true),
                HasUnconfirmedTags = table.Column<bool>(type: "boolean", nullable: false),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ClosetItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_ClosetItems_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Outfits",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Source = table.Column<string>(type: "text", nullable: false),
                Occasion = table.Column<string>(type: "text", nullable: false),
                Season = table.Column<string>(type: "text", nullable: false),
                WeatherCityId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                WeatherDate = table.Column<DateOnly>(type: "date", nullable: true),
                WeatherTempMaxC = table.Column<double>(type: "double precision", nullable: true),
                WeatherCondition = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Outfits", x => x.Id);
                table.ForeignKey(
                    name: "FK_Outfits_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "RefreshTokens",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                TokenHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                ExpiresAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                RevokedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                table.ForeignKey(
                    name: "FK_RefreshTokens_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ItemImages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ClosetItemId = table.Column<Guid>(type: "uuid", nullable: false),
                Role = table.Column<string>(type: "text", nullable: false),
                StorageKey = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                ContentType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Width = table.Column<int>(type: "integer", nullable: true),
                Height = table.Column<int>(type: "integer", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ItemImages", x => x.Id);
                table.ForeignKey(
                    name: "FK_ItemImages_ClosetItems_ClosetItemId",
                    column: x => x.ClosetItemId,
                    principalTable: "ClosetItems",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CalendarEntries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                OutfitId = table.Column<Guid>(type: "uuid", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                Kind = table.Column<string>(type: "text", nullable: false),
                Notes = table.Column<string>(type: "text", nullable: true),
                WeatherCityId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                WeatherTempMaxC = table.Column<double>(type: "double precision", nullable: true),
                WeatherCondition = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                WeatherSnapshotAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CalendarEntries", x => x.Id);
                table.ForeignKey(
                    name: "FK_CalendarEntries_Outfits_OutfitId",
                    column: x => x.OutfitId,
                    principalTable: "Outfits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CommunityPosts",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                OutfitId = table.Column<Guid>(type: "uuid", nullable: false),
                Caption = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CommunityPosts", x => x.Id);
                table.ForeignKey(
                    name: "FK_CommunityPosts_Outfits_OutfitId",
                    column: x => x.OutfitId,
                    principalTable: "Outfits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_CommunityPosts_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "OutfitItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                OutfitId = table.Column<Guid>(type: "uuid", nullable: false),
                ClosetItemId = table.Column<Guid>(type: "uuid", nullable: false),
                Slot = table.Column<int>(type: "integer", nullable: false),
                SortOrder = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OutfitItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_OutfitItems_ClosetItems_ClosetItemId",
                    column: x => x.ClosetItemId,
                    principalTable: "ClosetItems",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_OutfitItems_Outfits_OutfitId",
                    column: x => x.OutfitId,
                    principalTable: "Outfits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CommunityLikes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                CommunityPostId = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CommunityLikes", x => x.Id);
                table.ForeignKey(
                    name: "FK_CommunityLikes_CommunityPosts_CommunityPostId",
                    column: x => x.CommunityPostId,
                    principalTable: "CommunityPosts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CommunitySaves",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                CommunityPostId = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CommunitySaves", x => x.Id);
                table.ForeignKey(
                    name: "FK_CommunitySaves_CommunityPosts_CommunityPostId",
                    column: x => x.CommunityPostId,
                    principalTable: "CommunityPosts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CalendarEntries_OutfitId",
            table: "CalendarEntries",
            column: "OutfitId");

        migrationBuilder.CreateIndex(
            name: "IX_CalendarEntries_UserId_Date",
            table: "CalendarEntries",
            columns: new[] { "UserId", "Date" });

        migrationBuilder.CreateIndex(
            name: "IX_ClosetItems_UserId_IsDeleted_Category",
            table: "ClosetItems",
            columns: new[] { "UserId", "IsDeleted", "Category" });

        migrationBuilder.CreateIndex(
            name: "IX_CommunityLikes_CommunityPostId",
            table: "CommunityLikes",
            column: "CommunityPostId");

        migrationBuilder.CreateIndex(
            name: "IX_CommunityLikes_UserId_CommunityPostId",
            table: "CommunityLikes",
            columns: new[] { "UserId", "CommunityPostId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CommunityPosts_IsPublished_CreatedAtUtc",
            table: "CommunityPosts",
            columns: new[] { "IsPublished", "CreatedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_CommunityPosts_OutfitId",
            table: "CommunityPosts",
            column: "OutfitId");

        migrationBuilder.CreateIndex(
            name: "IX_CommunityPosts_UserId",
            table: "CommunityPosts",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_CommunitySaves_CommunityPostId",
            table: "CommunitySaves",
            column: "CommunityPostId");

        migrationBuilder.CreateIndex(
            name: "IX_CommunitySaves_UserId_CommunityPostId",
            table: "CommunitySaves",
            columns: new[] { "UserId", "CommunityPostId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_GenerationUsageEvents_UserId_CountedAtUtc",
            table: "GenerationUsageEvents",
            columns: new[] { "UserId", "CountedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_InviteCodes_CodeHash",
            table: "InviteCodes",
            column: "CodeHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ItemImages_ClosetItemId",
            table: "ItemImages",
            column: "ClosetItemId");

        migrationBuilder.CreateIndex(
            name: "IX_OutfitItems_ClosetItemId",
            table: "OutfitItems",
            column: "ClosetItemId");

        migrationBuilder.CreateIndex(
            name: "IX_OutfitItems_OutfitId",
            table: "OutfitItems",
            column: "OutfitId");

        migrationBuilder.CreateIndex(
            name: "IX_Outfits_UserId",
            table: "Outfits",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_TokenHash",
            table: "RefreshTokens",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_UserId",
            table: "RefreshTokens",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_ScanJobs_Status_CreatedAtUtc",
            table: "ScanJobs",
            columns: new[] { "Status", "CreatedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_ScanUsageEvents_UserId_CountedAtUtc",
            table: "ScanUsageEvents",
            columns: new[] { "UserId", "CountedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            table: "Users",
            column: "Email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CalendarEntries");

        migrationBuilder.DropTable(
            name: "CommunityLikes");

        migrationBuilder.DropTable(
            name: "CommunitySaves");

        migrationBuilder.DropTable(
            name: "GenerationUsageEvents");

        migrationBuilder.DropTable(
            name: "InviteCodes");

        migrationBuilder.DropTable(
            name: "ItemImages");

        migrationBuilder.DropTable(
            name: "OutfitItems");

        migrationBuilder.DropTable(
            name: "RefreshTokens");

        migrationBuilder.DropTable(
            name: "ScanJobs");

        migrationBuilder.DropTable(
            name: "ScanUsageEvents");

        migrationBuilder.DropTable(
            name: "CommunityPosts");

        migrationBuilder.DropTable(
            name: "ClosetItems");

        migrationBuilder.DropTable(
            name: "Outfits");

        migrationBuilder.DropTable(
            name: "Users");
    }
}
