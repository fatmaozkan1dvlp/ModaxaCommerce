using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modaxa.Infrastructure.Persistence.Migrations
{
    public partial class AddPublishJobRequestSnapshot : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RequestSnapshotJson",
                table: "PublishJobs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequestSnapshotHash",
                table: "PublishJobs",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequestSnapshotJson", table: "PublishJobs");

            migrationBuilder.DropColumn(
                name: "RequestSnapshotHash", table: "PublishJobs");
        }
    }
}
