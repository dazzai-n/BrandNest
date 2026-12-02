using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace BrandNest.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCollaborationProposal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CollaborationProposals",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    BrandId = table.Column<int>(type: "int", nullable: false),
                    InfluencerProfileId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    Requirements = table.Column<string>(type: "varchar(2000)", maxLength: 2000, nullable: true),
                    ContentDeliverables = table.Column<string>(type: "varchar(2000)", maxLength: 2000, nullable: true),
                    Budget = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Deadline = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    LastOfferBy = table.Column<string>(type: "varchar(191)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "char(36)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollaborationProposals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CollaborationProposals_AspNetUsers_LastOfferBy",
                        column: x => x.LastOfferBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CollaborationProposals_Brands_BrandId",
                        column: x => x.BrandId,
                        principalTable: "Brands",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CollaborationProposals_InfluencerProfiles_InfluencerProfileId",
                        column: x => x.InfluencerProfileId,
                        principalTable: "InfluencerProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ProposalNegotiationEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    ProposalId = table.Column<int>(type: "int", nullable: false),
                    SenderUserId = table.Column<string>(type: "varchar(191)", nullable: false),
                    EntryType = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "varchar(2000)", maxLength: 2000, nullable: true),
                    ProposedBudget = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    ProposedDeadline = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProposalNegotiationEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProposalNegotiationEntries_AspNetUsers_SenderUserId",
                        column: x => x.SenderUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProposalNegotiationEntries_CollaborationProposals_ProposalId",
                        column: x => x.ProposalId,
                        principalTable: "CollaborationProposals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_CollaborationProposals_BrandId",
                table: "CollaborationProposals",
                column: "BrandId");

            migrationBuilder.CreateIndex(
                name: "IX_CollaborationProposals_InfluencerProfileId",
                table: "CollaborationProposals",
                column: "InfluencerProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_CollaborationProposals_LastOfferBy",
                table: "CollaborationProposals",
                column: "LastOfferBy");

            migrationBuilder.CreateIndex(
                name: "IX_ProposalNegotiationEntries_ProposalId",
                table: "ProposalNegotiationEntries",
                column: "ProposalId");

            migrationBuilder.CreateIndex(
                name: "IX_ProposalNegotiationEntries_SenderUserId",
                table: "ProposalNegotiationEntries",
                column: "SenderUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProposalNegotiationEntries");

            migrationBuilder.DropTable(
                name: "CollaborationProposals");
        }
    }
}
