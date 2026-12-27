namespace Vairas.Scheduling.Tests.Infrastructure;

/// <summary>The real Scheduling HTTP pipeline (routing, JWT validation, authorization, limiter, ProblemDetails) over in-memory owners.</summary>
public sealed class SideChannelHost : WebApplicationFactory<SchedulingProgram>
{
    public const string Issuer = "https://localhost:7100";
    private readonly RsaSecurityKey key = new(RSA.Create(2048)) { KeyId = "side-channel-test" };
    public TestWorld World { get; set; } = new();
    public readonly AuditSink Audit = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseContentRoot(Path.Combine(PostgresFixture.Root, "Vairas.Scheduling"));
        builder.ConfigureAppConfiguration(
            (_, c) =>
                c.AddInMemoryCollection(
                    new Dictionary<string, string?> { ["ConnectionStrings:Scheduling"] = "Host=unused.invalid" }
                )
        );
        builder.ConfigureTestServices(services =>
        {
            services.AddScoped(_ => World.Services);
            services.AddScoped(provider => provider.GetRequiredService<SchedulingServices>().Lessons);
            services.AddScoped(provider => provider.GetRequiredService<SchedulingServices>().Operations);
            services.AddScoped(provider => provider.GetRequiredService<SchedulingServices>().Requests);
            services.AddScoped(provider => provider.GetRequiredService<SchedulingServices>().Rules);
            services.AddScoped(provider => provider.GetRequiredService<SchedulingServices>().Assessments);
            services.AddScoped(provider => provider.GetRequiredService<SchedulingServices>().Availability);
            services.AddScoped(provider => provider.GetRequiredService<SchedulingServices>().Previews);
            services.AddScoped<ISchedulingActorFactory>(_ => new ClaimActors(this));
            services.AddSingleton<ILoggerProvider>(Audit);
            services.PostConfigure<JwtBearerOptions>("User", o =>
            {
                var config = new OpenIdConnectConfiguration { Issuer = Issuer };
                config.SigningKeys.Add(key);
                o.Configuration = config;
                o.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(config);
            });
        });
    }

    public string Token(Guid subject) =>
        new JsonWebTokenHandler().CreateToken(
            new SecurityTokenDescriptor
            {
                Issuer = Issuer,
                Audience = "vairas-scheduling",
                Expires = DateTime.UtcNow.AddHours(1),
                Claims = new Dictionary<string, object> { ["sub"] = subject.ToString() },
                SigningCredentials = new(key, SecurityAlgorithms.RsaSha256),
            }
        );

    /// <summary>Synthetic actor: the authenticated subject becomes the acting user of the current world.</summary>
    private sealed class ClaimActors(SideChannelHost host) : ISchedulingActorFactory
    {
        public Task<SchedulingActor> CreateAsync(HttpContext http, CancellationToken ct)
        {
            var user = Guid.Parse(http.User.FindFirst("sub")!.Value);
            return Task.FromResult(host.World.Actor with { IdentityId = user, UserId = user });
        }
    }
}
