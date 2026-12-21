using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WiseClothes.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221214630_AddEmailVerificationAndActionTokens : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "EmailVerifiedAtUtc",
            table: "Users",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "UserActionTokens",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Purpose = table.Column<string>(type: "text", nullable: false),
                TokenHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                ExpiresAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UsedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserActionTokens", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_UserActionTokens_TokenHash",
            table: "UserActionTokens",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UserActionTokens_UserId_Purpose",
            table: "UserActionTokens",
            columns: new[] { "UserId", "Purpose" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "UserActionTokens");

        migrationBuilder.DropColumn(
            name: "EmailVerifiedAtUtc",
            table: "Users");
    }
}
