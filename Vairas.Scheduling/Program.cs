var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddJsonLogging();

// The connection strings are read when they are first needed, so a host built for a test can still replace the
// configuration. DatabaseOptionsValidator stops the service at startup when one is missing. The reservation
// authority and the outbox worker connect with their own, separately granted database roles.
builder
    .Services.AddBusiness()
    .AddPersistence(
        provider => provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.Scheduling,
        provider => provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.ReservationAuthority,
        provider => provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.Outbox
    )
    .AddApi(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<CorrelationMiddleware>();
app.UseExceptionHandler();
app.UseProblemStatusCodePages();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseAuthentication();
app.UseMiddleware<ReadPreviewDelegationMiddleware>();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.MapServiceHealthChecks();
app.MapOpenApiDocument();

app.Run();

public partial class Program;
