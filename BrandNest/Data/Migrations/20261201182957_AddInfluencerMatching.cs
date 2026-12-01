using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrandNest.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddInfluencerMatching : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Bio",
                table: "InfluencerProfiles",
                type: "varchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "BudgetMax",
                table: "InfluencerProfiles",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "BudgetMin",
                table: "InfluencerProfiles",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsAvailable",
                table: "InfluencerProfiles",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "CollaborationBudget",
                table: "Brands",
                type: "decimal(18,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Bio",
                table: "InfluencerProfiles");

            migrationBuilder.DropColumn(
                name: "BudgetMax",
                table: "InfluencerProfiles");

            migrationBuilder.DropColumn(
                name: "BudgetMin",
                table: "InfluencerProfiles");

            migrationBuilder.DropColumn(
                name: "IsAvailable",
                table: "InfluencerProfiles");

            migrationBuilder.DropColumn(
                name: "CollaborationBudget",
                table: "Brands");
        }
    }
}
