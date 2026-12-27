using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vairas.Scheduling.Persistence.Migrations;

/// <summary>
/// Stores the 11 enum columns as text holding the C# name of the value and drops the 6 enum types. No value
/// changes: the labels of the types already were those names. Each column gets a check that lists its values,
/// because a text column does not refuse an unknown one by itself.
/// </summary>
public partial class EnumsAsText : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(CanonicalSql.Read("EnumsAsText.sql"));
    }

    /// <summary>Nothing is removed on the way up, so the migration can be rolled back.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(CanonicalSql.Read("EnumsAsTextRollback.sql"));
    }
}
