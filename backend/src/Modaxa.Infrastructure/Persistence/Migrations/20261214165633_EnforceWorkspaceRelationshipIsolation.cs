using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modaxa.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnforceWorkspaceRelationshipIsolation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {


            migrationBuilder.Sql(
                            """
                IF EXISTS
                (
                    SELECT 1
                    FROM dbo.ProductCategories pc
                    INNER JOIN dbo.Products p
                        ON pc.ProductId = p.Id
                    INNER JOIN dbo.Categories c
                        ON pc.CategoryId = c.Id
                    WHERE p.WorkspaceId <> c.WorkspaceId
                )
                BEGIN
                    THROW 50001,
                        'Cross-workspace product category relationship detected.',
                        1;
                END;

                IF EXISTS
                (
                    SELECT 1
                    FROM dbo.Products p
                    INNER JOIN dbo.Categories c
                        ON p.CategoryId = c.Id
                    WHERE p.WorkspaceId <> c.WorkspaceId
                )
                BEGIN
                    THROW 50002,
                        'Cross-workspace legacy category relationship detected.',
                        1;
                END;

                UPDATE pc
                SET pc.WorkspaceId = p.WorkspaceId
                FROM dbo.ProductCategories pc
                INNER JOIN dbo.Products p
                    ON pc.ProductId = p.Id
                WHERE pc.WorkspaceId IS NULL;

                IF EXISTS
                (
                    SELECT 1
                    FROM dbo.ProductCategories pc
                    INNER JOIN dbo.Products p
                        ON pc.ProductId = p.Id
                    INNER JOIN dbo.Categories c
                        ON pc.CategoryId = c.Id
                    WHERE pc.WorkspaceId IS NULL
                       OR pc.WorkspaceId <> p.WorkspaceId
                       OR pc.WorkspaceId <> c.WorkspaceId
                )
                BEGIN
                    THROW 50003,
                        'ProductCategory workspace validation failed.',
                        1;
                END;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_ProductCategories_Categories_CategoryId",
                table: "ProductCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductCategories_Products_ProductId",
                table: "ProductCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_Products_Categories_CategoryId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_CategoryId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_ProductCategories_CategoryId",
                table: "ProductCategories");

            migrationBuilder.AlterColumn<Guid>(
                name: "WorkspaceId",
                table: "ProductCategories",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Products_WorkspaceId_Id",
                table: "Products",
                columns: new[] { "WorkspaceId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Categories_WorkspaceId_Id",
                table: "Categories",
                columns: new[] { "WorkspaceId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Products_WorkspaceId_CategoryId",
                table: "Products",
                columns: new[] { "WorkspaceId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductCategories_WorkspaceId_CategoryId",
                table: "ProductCategories",
                columns: new[] { "WorkspaceId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductCategories_WorkspaceId_ProductId",
                table: "ProductCategories",
                columns: new[] { "WorkspaceId", "ProductId" });

            migrationBuilder.AddForeignKey(
                name: "FK_ProductCategories_Categories_WorkspaceId_CategoryId",
                table: "ProductCategories",
                columns: new[] { "WorkspaceId", "CategoryId" },
                principalTable: "Categories",
                principalColumns: new[] { "WorkspaceId", "Id" });

            migrationBuilder.AddForeignKey(
                name: "FK_ProductCategories_Products_WorkspaceId_ProductId",
                table: "ProductCategories",
                columns: new[] { "WorkspaceId", "ProductId" },
                principalTable: "Products",
                principalColumns: new[] { "WorkspaceId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_Categories_WorkspaceId_CategoryId",
                table: "Products",
                columns: new[] { "WorkspaceId", "CategoryId" },
                principalTable: "Categories",
                principalColumns: new[] { "WorkspaceId", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductCategories_Categories_WorkspaceId_CategoryId",
                table: "ProductCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductCategories_Products_WorkspaceId_ProductId",
                table: "ProductCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_Products_Categories_WorkspaceId_CategoryId",
                table: "Products");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Products_WorkspaceId_Id",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_WorkspaceId_CategoryId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_ProductCategories_WorkspaceId_CategoryId",
                table: "ProductCategories");

            migrationBuilder.DropIndex(
                name: "IX_ProductCategories_WorkspaceId_ProductId",
                table: "ProductCategories");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Categories_WorkspaceId_Id",
                table: "Categories");

            migrationBuilder.AlterColumn<Guid>(
                name: "WorkspaceId",
                table: "ProductCategories",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.CreateIndex(
                name: "IX_Products_CategoryId",
                table: "Products",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductCategories_CategoryId",
                table: "ProductCategories",
                column: "CategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductCategories_Categories_CategoryId",
                table: "ProductCategories",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductCategories_Products_ProductId",
                table: "ProductCategories",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_Categories_CategoryId",
                table: "Products",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
