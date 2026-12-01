using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ABAPKnowledgeBase.Data.Migrations
{
    /// <inheritdoc />
    public partial class PratikYuzde : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Percent",
                table: "PracticeProgress",
                type: "INTEGER",
                nullable: true);
            // Eski işaretler: çözdüm → %100, çözemedim → %0.
            migrationBuilder.Sql("UPDATE PracticeProgress SET Percent = CASE Status WHEN 2 THEN 100 ELSE 0 END WHERE Status IN (2, 3);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Percent",
                table: "PracticeProgress");
        }
    }
}
