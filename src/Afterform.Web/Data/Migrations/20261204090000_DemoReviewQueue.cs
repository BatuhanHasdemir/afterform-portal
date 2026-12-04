using Microsoft.EntityFrameworkCore.Migrations;

namespace Afterform.Web.Data.Migrations;

public partial class DemoReviewQueue : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.CreateIndex("IX_DemoSubmissions_Status_CreatedAt_Id", "DemoSubmissions", new[] { "Status", "CreatedAt", "Id" });

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropIndex("IX_DemoSubmissions_Status_CreatedAt_Id", "DemoSubmissions");
}
