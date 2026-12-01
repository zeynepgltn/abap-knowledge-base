using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ABAPKnowledgeBase.Data.Migrations
{
    /// <inheritdoc />
    public partial class CokluKaynak : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NoteSources",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    NoteId = table.Column<int>(type: "INTEGER", nullable: false),
                    SourceId = table.Column<int>(type: "INTEGER", nullable: false),
                    Order = table.Column<int>(type: "INTEGER", nullable: false),
                    Page = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NoteSources", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NoteSources_Notes_NoteId",
                        column: x => x.NoteId,
                        principalTable: "Notes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_NoteSources_Sources_SourceId",
                        column: x => x.SourceId,
                        principalTable: "Sources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NoteSources_NoteId_Order",
                table: "NoteSources",
                columns: new[] { "NoteId", "Order" });

            migrationBuilder.CreateIndex(
                name: "IX_NoteSources_SourceId",
                table: "NoteSources",
                column: "SourceId");

            // Var olan tek kaynak (ve sayfası) yeni tabloya notun ilk kaynağı olarak taşınır; eski sütunlar ondan sonra silinir.
            migrationBuilder.Sql("INSERT INTO NoteSources (NoteId, SourceId, \"Order\", Page) SELECT Id, SourceId, 1, SourcePage FROM Notes WHERE SourceId IS NOT NULL;");

            migrationBuilder.DropForeignKey(
                name: "FK_Notes_Sources_SourceId",
                table: "Notes");

            migrationBuilder.DropIndex(
                name: "IX_Notes_SourceId",
                table: "Notes");

            migrationBuilder.DropColumn(
                name: "SourceId",
                table: "Notes");

            migrationBuilder.DropColumn(
                name: "SourcePage",
                table: "Notes");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SourceId",
                table: "Notes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourcePage",
                table: "Notes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notes_SourceId",
                table: "Notes",
                column: "SourceId");

            migrationBuilder.AddForeignKey(
                name: "FK_Notes_Sources_SourceId",
                table: "Notes",
                column: "SourceId",
                principalTable: "Sources",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            // Geri alırken her notun ilk kaynağı eski sütunlara yazılır (diğer kaynaklar kaybolur).
            migrationBuilder.Sql("UPDATE Notes SET SourceId = (SELECT ns.SourceId FROM NoteSources ns WHERE ns.NoteId = Notes.Id ORDER BY ns.\"Order\" LIMIT 1), SourcePage = (SELECT ns.Page FROM NoteSources ns WHERE ns.NoteId = Notes.Id ORDER BY ns.\"Order\" LIMIT 1);");

            migrationBuilder.DropTable(
                name: "NoteSources");
        }
    }
}
