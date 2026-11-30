using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vairas.Scheduling.Persistance.Migrations
{
    /// <summary>Owner-only import of a versioned catalogue of mandatory rules.</summary>
    public partial class LegalRuleCatalogue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(CanonicalSql.Read("legal-rule-catalogue.sql"));

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("DROP FUNCTION scheduling_import_legal_rules(jsonb, boolean);");
    }
}
