using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ValMati.SkillsPlayground.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261228103300_IgnoreSpacesAndCaseInCopyIdentifiers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Copies_Identifier",
            table: "Copies");

        migrationBuilder.AddColumn<string>(
            name: "NormalizedIdentifier",
            table: "Copies",
            type: "text",
            nullable: false,
            defaultValue: "");

        // Tidies the identifiers of the Copies that already exist, which cannot be undone.
        // Fails if two of them now count as the same identifier.
        // The non-breaking spaces are listed because PostgreSQL may not count them as white space.
        migrationBuilder.Sql(
            """
            UPDATE "Copies"
            SET "Identifier" = btrim(regexp_replace("Identifier", '[\s\u00a0\u2007\u202f]+', ' ', 'g'), ' ');
            UPDATE "Copies"
            SET "NormalizedIdentifier" = upper("Identifier");
            """);

        migrationBuilder.CreateIndex(
            name: "IX_Copies_NormalizedIdentifier",
            table: "Copies",
            column: "NormalizedIdentifier",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Copies_NormalizedIdentifier",
            table: "Copies");

        migrationBuilder.DropColumn(
            name: "NormalizedIdentifier",
            table: "Copies");

        migrationBuilder.CreateIndex(
            name: "IX_Copies_Identifier",
            table: "Copies",
            column: "Identifier",
            unique: true);
    }
}
