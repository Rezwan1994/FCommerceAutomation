using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BizPilotAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPlanDisplayAndFeatureFlags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "allow_content_scheduling",
                table: "subscription_plans",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "allow_marketing_studio",
                table: "subscription_plans",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "display_order",
                table: "subscription_plans",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "features_json",
                table: "subscription_plans",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "is_popular",
                table: "subscription_plans",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "tagline",
                table: "subscription_plans",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "allow_content_scheduling",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "allow_marketing_studio",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "display_order",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "features_json",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "is_popular",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "tagline",
                table: "subscription_plans");
        }
    }
}
