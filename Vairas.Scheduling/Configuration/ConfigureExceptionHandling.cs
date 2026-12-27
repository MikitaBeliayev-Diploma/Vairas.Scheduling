using Microsoft.AspNetCore.Mvc;
using Vairas.Scheduling.Middleware;

namespace Vairas.Scheduling.Configuration;

public static class ConfigureExceptionHandling
{
    public static IServiceCollection AddExceptionHandling(this IServiceCollection services)
    {
        services.Configure<ApiBehaviorOptions>(options =>
            options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(
                new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = ApiConstants.InvalidRequestTitle,
                    Extensions =
                    {
                        { ApiConstants.ProblemCodeField, ApiErrorCodes.ValidationFailed },
                        { ApiConstants.ProblemCorrelationIdField, CorrelationMiddleware.Id(context.HttpContext) },
                    },
                }
            )
            {
                ContentTypes = { ApiConstants.ProblemContentType },
            }
        );
        services.AddProblemDetails();
        services.AddExceptionHandler<ApiExceptionHandler>();
        return services;
    }
}
