using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modaxa.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkspaceOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "WorkspaceId",
                table: "Products",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkspaceId",
                table: "Categories",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_WorkspaceId_SKU",
                table: "Products",
                columns: new[] { "WorkspaceId", "SKU" });

            migrationBuilder.CreateIndex(
                name: "IX_Products_WorkspaceId_Status",
                table: "Products",
                columns: new[] { "WorkspaceId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Categories_WorkspaceId_Name",
                table: "Categories",
                columns: new[] { "WorkspaceId", "Name" });

            migrationBuilder.AddForeignKey(
                name: "FK_Categories_Workspaces_WorkspaceId",
                table: "Categories",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_Workspaces_WorkspaceId",
                table: "Products",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Categories_Workspaces_WorkspaceId",
                table: "Categories");

            migrationBuilder.DropForeignKey(
                name: "FK_Products_Workspaces_WorkspaceId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_WorkspaceId_SKU",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_WorkspaceId_Status",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Categories_WorkspaceId_Name",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "Categories");
        }
    }
}
