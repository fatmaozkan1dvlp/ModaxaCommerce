using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modaxa.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RequireWorkspaceOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_ShopierProductId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Categories_ShopierCategoryId",
                table: "Categories");

            migrationBuilder.AlterColumn<Guid>(
                name: "WorkspaceId",
                table: "Products",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "WorkspaceId",
                table: "Categories",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_WorkspaceId_ShopierProductId",
                table: "Products",
                columns: new[] { "WorkspaceId", "ShopierProductId" },
                unique: true,
                filter: "[ShopierProductId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_WorkspaceId_ShopierCategoryId",
                table: "Categories",
                columns: new[] { "WorkspaceId", "ShopierCategoryId" },
                unique: true,
                filter: "[ShopierCategoryId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_WorkspaceId_ShopierProductId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Categories_WorkspaceId_ShopierCategoryId",
                table: "Categories");

            migrationBuilder.AlterColumn<Guid>(
                name: "WorkspaceId",
                table: "Products",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "WorkspaceId",
                table: "Categories",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.CreateIndex(
                name: "IX_Products_ShopierProductId",
                table: "Products",
                column: "ShopierProductId",
                unique: true,
                filter: "[ShopierProductId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_ShopierCategoryId",
                table: "Categories",
                column: "ShopierCategoryId",
                unique: true,
                filter: "[ShopierCategoryId] IS NOT NULL");
        }
    }
}
