using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WiseClothes.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221200316_AddStripeBilling : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "StripeCustomerId",
            table: "Users",
            type: "character varying(128)",
            maxLength: 128,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "StripeSubscriptionId",
            table: "Users",
            type: "character varying(128)",
            maxLength: 128,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Users_StripeCustomerId",
            table: "Users",
            column: "StripeCustomerId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Users_StripeCustomerId",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "StripeCustomerId",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "StripeSubscriptionId",
            table: "Users");
    }
}
