using Microsoft.EntityFrameworkCore;
using Npgsql;
using Vairas.Scheduling.Business;

namespace Vairas.Scheduling.Persistance;

/// <summary>
/// Translates provider-specific failures to application exceptions at the persistence boundary, so the API layer never
/// classifies EF Core, Npgsql or SQLSTATE values. Original exceptions are kept as inner exceptions for diagnostics.
/// </summary>
public static class DatabaseExceptionTranslator
{
    /// <summary>
    /// Constraints whose violation is an expected business outcome. Anything else that fires a foreign-key or check
    /// constraint is treated as an unexpected integrity failure (see <see cref="PersistenceFailureException"/>).
    /// </summary>
    private static readonly HashSet<string> BusinessConstraints = new(StringComparer.Ordinal);

    // Only demonstrated schema constraints represent expected operation conflicts. Unknown uniqueness is an integrity defect.
    private static readonly HashSet<string> UniqueConflicts = new(StringComparer.Ordinal)
    {
        "scheduling_operation_pkey",
    };
    private static readonly HashSet<string> ExclusionConflicts = new(StringComparer.Ordinal)
    {
        "active_resource_no_overlap",
    };

    public static Exception? Translate(Exception exception)
    {
        if (exception is OperationCanceledException or BusinessException or PersistenceFailureException)
        {
            return null;
        }

        if (exception is DbUpdateConcurrencyException)
        {
            return new ConflictException("REVISION_CONFLICT", "The resource has changed.", exception);
        }

        var postgres =
            exception as PostgresException ?? (exception as DbUpdateException)?.InnerException as PostgresException;
        if (postgres is not null)
        {
            return postgres.SqlState switch
            {
                PostgresErrorCodes.UniqueViolation
                    when postgres.ConstraintName is { } unique && UniqueConflicts.Contains(unique) =>
                    new ConflictException(
                        "RELATIONSHIP_CONFLICT",
                        "The command conflicts with existing state.",
                        exception
                    ),
                // AC-083/AC-089: losing a race for a slot is the same generic unavailability as finding the slot taken.
                PostgresErrorCodes.ExclusionViolation
                    when postgres.ConstraintName is { } exclusion && ExclusionConflicts.Contains(exclusion) =>
                    new ConflictException("RESOURCE_UNAVAILABLE", "The requested time is not available.", exception),
                PostgresErrorCodes.SerializationFailure
                or PostgresErrorCodes.DeadlockDetected
                or PostgresErrorCodes.LockNotAvailable => new ServiceUnavailableException(
                    "RETRY_REQUIRED",
                    "Retry the same operation.",
                    exception
                ),
                PostgresErrorCodes.ForeignKeyViolation
                or PostgresErrorCodes.CheckViolation
                    when postgres.ConstraintName is { } name && BusinessConstraints.Contains(name) =>
                    new ConflictException("BUSINESS_RULE_REJECTED", "The command violates a business rule.", exception),
                _ => new PersistenceFailureException(postgres.SqlState, postgres.ConstraintName, exception),
            };
        }

        if (exception is NpgsqlException { IsTransient: true })
        {
            return new ServiceUnavailableException("DATABASE_UNAVAILABLE", "The database is unavailable.", exception);
        }

        if (exception is DbUpdateException)
        {
            return new PersistenceFailureException(null, null, exception);
        }

        return null;
    }

    /// <summary>Runs a database operation and throws the translated exception when the failure is recognised.</summary>
    public static async Task<T> GuardAsync<T>(Func<Task<T>> operation)
    {
        try
        {
            return await operation();
        }
        catch (Exception e) when (Translate(e) is not null)
        {
            throw Translate(e)!;
        }
    }

    public static async Task GuardAsync(Func<Task> operation)
    {
        try
        {
            await operation();
        }
        catch (Exception e) when (Translate(e) is not null)
        {
            throw Translate(e)!;
        }
    }
}
