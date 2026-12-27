using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Vairas.Scheduling.Business;
using Vairas.Scheduling.Configuration.Options;

namespace Vairas.Scheduling.Integrations;

public interface ISchedulingActorFactory
{
    Task<SchedulingActor> CreateAsync(HttpContext http, CancellationToken ct);
}
