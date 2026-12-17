using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modaxa.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductListings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProductListings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkspaceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StoreId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExternalProductId = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ExternalProductUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    TitleOverride = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    DescriptionOverride = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PriceOverride = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    StockOverride = table.Column<int>(type: "int", nullable: true),
                    CurrencyOverride = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    LastPublishError = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    PublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastSyncedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ExternalCreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ExternalUpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductListings", x => x.Id);
                    table.UniqueConstraint("AK_ProductListings_WorkspaceId_Id", x => new { x.WorkspaceId, x.Id });
                    table.CheckConstraint("CK_ProductListings_PriceOverride", "[PriceOverride] IS NULL OR [PriceOverride] > 0");
                    table.CheckConstraint("CK_ProductListings_Status", "[Status] IN (0, 1, 2, 3, 4, 5, 6)");
                    table.CheckConstraint("CK_ProductListings_StockOverride", "[StockOverride] IS NULL OR [StockOverride] >= 0");
                    table.ForeignKey(
                        name: "FK_ProductListings_Products_WorkspaceId_ProductId",
                        columns: x => new { x.WorkspaceId, x.ProductId },
                        principalTable: "Products",
                        principalColumns: new[] { "WorkspaceId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductListings_Stores_WorkspaceId_StoreId",
                        columns: x => new { x.WorkspaceId, x.StoreId },
                        principalTable: "Stores",
                        principalColumns: new[] { "WorkspaceId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductListings_WorkspaceId_ProductId_StoreId",
                table: "ProductListings",
                columns: new[] { "WorkspaceId", "ProductId", "StoreId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductListings_WorkspaceId_StoreId_ExternalProductId",
                table: "ProductListings",
                columns: new[] { "WorkspaceId", "StoreId", "ExternalProductId" },
                unique: true,
                filter: "[ExternalProductId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProductListings_WorkspaceId_StoreId_Status",
                table: "ProductListings",
                columns: new[] { "WorkspaceId", "StoreId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductListings");
        }
    }
}
