using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vairas.Scheduling.Persistance.Migrations
{
    /// <summary>AC-024: an additional lesson states its reason whether it is practical or theoretical.</summary>
    [DbContext(typeof(SchedulingDbContext))]
    [Migration("20261201150000_TheoryLessonReason")]
    public partial class TheoryLessonReason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
            "ALTER TABLE lesson DROP CONSTRAINT lesson_reason; ALTER TABLE lesson ADD CONSTRAINT lesson_reason CHECK (reason IS NULL OR (reason = btrim(reason) AND reason <> ''));");

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
            "ALTER TABLE lesson DROP CONSTRAINT lesson_reason; ALTER TABLE lesson ADD CONSTRAINT lesson_reason CHECK (reason IS NULL OR (kind = 'Practical' AND reason = btrim(reason) AND reason <> ''));");
    }
}
