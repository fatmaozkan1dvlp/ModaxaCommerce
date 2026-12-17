using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modaxa.Infrastructure.Persistence.Migrations
{
    public partial class AddPublishJobLeases : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LeaseId",
                table: "PublishJobs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LeaseExpiresAt",
                table: "PublishJobs",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PublishJobs_Status_LeaseExpiresAt",
                table: "PublishJobs",
                columns: new[] { "Status", "LeaseExpiresAt" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PublishJobs_Status_LeaseExpiresAt",
                table: "PublishJobs");

            migrationBuilder.DropColumn(
                name: "LeaseId",
                table: "PublishJobs");

            migrationBuilder.DropColumn(
                name: "LeaseExpiresAt",
                table: "PublishJobs");
        }
    }
}
