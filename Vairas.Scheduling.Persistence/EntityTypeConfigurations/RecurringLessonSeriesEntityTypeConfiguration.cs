namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class RecurringLessonSeriesEntityTypeConfiguration : IEntityTypeConfiguration<RecurringLessonSeries>
{
    public void Configure(EntityTypeBuilder<RecurringLessonSeries> builder)
    {
        builder.ToTable("recurring_lesson_series", tb =>
        {
            tb.HasCheckConstraint("recurrence_positive", @"recurrence_interval > 0 AND duration_minutes > 0");
            tb.HasCheckConstraint(
                "recurrence_end_choice",
                @"(ends_on IS NOT NULL)::int + (occurrence_count IS NOT NULL)::int = 1"
            );
            tb.HasCheckConstraint("recurrence_end_range", @"ends_on IS NULL OR ends_on >= starts_on");
            tb.HasCheckConstraint("recurrence_count", @"occurrence_count IS NULL OR occurrence_count > 0");
            tb.HasCheckConstraint(
                "recurrence_weekdays",
                @"(frequency = 'Daily' AND coalesce(cardinality(weekdays),0) = 0) OR (frequency = 'Weekly' AND weekdays IS NOT NULL AND cardinality(weekdays) BETWEEN 1 AND 7 AND weekdays <@ ARRAY[1,2,3,4,5,6,7]::smallint[])"
            );
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.SchoolId).IsRequired();
        builder.Property(x => x.Kind).HasColumnType("lesson_kind").IsRequired();
        builder.Property(x => x.Frequency).HasColumnType("recurrence_frequency").IsRequired();
        builder.Property(x => x.RecurrenceInterval).IsRequired().HasDefaultValue(1);
        builder.Property(x => x.Weekdays).HasColumnType("smallint[]");
        builder.Property(x => x.LocalStartTime).HasColumnType("time").IsRequired();
        builder.Property(x => x.DurationMinutes).IsRequired();
        builder.Property(x => x.TimeZone).HasMaxLength(80).IsRequired();
        builder.Property(x => x.StartsOn).HasColumnType("date").IsRequired();
        builder.Property(x => x.EndsOn).HasColumnType("date");
        builder.HasAlternateKey(x => new
        {
            x.Id,
            x.SchoolId,
            x.Kind,
        });
    }
}
