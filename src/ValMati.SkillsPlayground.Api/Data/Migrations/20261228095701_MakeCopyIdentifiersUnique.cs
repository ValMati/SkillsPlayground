using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ValMati.SkillsPlayground.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261228095701_MakeCopyIdentifiersUnique : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_Copies_Identifier",
            table: "Copies",
            column: "Identifier",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Copies_Identifier",
            table: "Copies");
    }
}
