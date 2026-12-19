using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace BrandNest.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBrandPages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BrandPages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    BrandId = table.Column<int>(type: "int", nullable: false),
                    LogoPath = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true),
                    BannerPath = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true),
                    Tagline = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    About = table.Column<string>(type: "varchar(4000)", maxLength: 4000, nullable: true),
                    PrimaryColor = table.Column<string>(type: "varchar(7)", maxLength: 7, nullable: true),
                    SecondaryColor = table.Column<string>(type: "varchar(7)", maxLength: 7, nullable: true),
                    ContactEmail = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    ContactPhone = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true),
                    WebsiteUrl = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true),
                    FacebookUrl = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true),
                    InstagramUrl = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true),
                    XUrl = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true),
                    YouTubeUrl = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true),
                    TikTokUrl = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BrandPages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BrandPages_Brands_BrandId",
                        column: x => x.BrandId,
                        principalTable: "Brands",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_BrandPages_BrandId",
                table: "BrandPages",
                column: "BrandId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BrandPages");
        }
    }
}
