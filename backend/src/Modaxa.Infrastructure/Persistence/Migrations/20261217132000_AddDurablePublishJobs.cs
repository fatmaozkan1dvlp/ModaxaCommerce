using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modaxa.Infrastructure.Persistence.Migrations
{
    public partial class AddDurablePublishJobs : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_ProductListings_WorkspaceId_Id_ProductId_StoreId",
                table: "ProductListings",
                columns: new[] { "WorkspaceId", "Id", "ProductId", "StoreId" });

            migrationBuilder.CreateTable(
                name: "PublishJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkspaceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StoreId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductListingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClientRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    AttemptCount = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FinishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RemoteOperationId = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemoteProductId = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    LastErrorCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    LastErrorMessage = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PublishJobs", x => x.Id);
                    table.UniqueConstraint(
                        "AK_PublishJobs_WorkspaceId_Id",
                        x => new { x.WorkspaceId, x.Id });
                    table.CheckConstraint(
                        "CK_PublishJobs_Attempts",
                        "[AttemptCount] >= 0");
                    table.CheckConstraint(
                        "CK_PublishJobs_Status",
                        "[Status] IN (0, 1, 2, 3, 4, 5)");
                    table.ForeignKey(
                        name: "FK_PublishJobs_ProductListings_WorkspaceId_ProductListingId_ProductId_StoreId",
                        columns: x => new
                        {
                            x.WorkspaceId, x.ProductListingId, x.ProductId, x.StoreId
                        },
                        principalTable: "ProductListings",
                        principalColumns: new[]
                        {
                            "WorkspaceId", "Id", "ProductId", "StoreId"
                        },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PublishJobs_Status_CreatedAt",
                table: "PublishJobs",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PublishJobs_WorkspaceId_ProductListingId",
                table: "PublishJobs",
                columns: new[] { "WorkspaceId", "ProductListingId" },
                unique: true,
                filter: "[Status] IN (0, 1, 4)");

            migrationBuilder.CreateIndex(
                name: "IX_PublishJobs_WorkspaceId_ProductListingId_ProductId_StoreId",
                table: "PublishJobs",
                columns: new[]
                {
                    "WorkspaceId", "ProductListingId", "ProductId", "StoreId"
                });

            migrationBuilder.CreateIndex(
                name: "IX_PublishJobs_WorkspaceId_StoreId_ClientRequestId",
                table: "PublishJobs",
                columns: new[] { "WorkspaceId", "StoreId", "ClientRequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PublishJobs_WorkspaceId_StoreId_Status_CreatedAt",
                table: "PublishJobs",
                columns: new[] { "WorkspaceId", "StoreId", "Status", "CreatedAt" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "PublishJobs");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_ProductListings_WorkspaceId_Id_ProductId_StoreId",
                table: "ProductListings");
        }
    }
}
