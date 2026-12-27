namespace Vairas.Scheduling.Configuration;

public static class ExceptionHandlingConfiguration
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

    /// <summary>An error status that was set without a body, such as an unknown path, is answered with a problem too.</summary>
    public static WebApplication UseProblemStatusCodePages(this WebApplication app)
    {
        app.UseStatusCodePages(context =>
            context.HttpContext.WriteProblemAsync(
                context.HttpContext.Response.StatusCode,
                ApiErrorCodes.HttpError,
                ApiConstants.RequestNotCompletedTitle
            )
        );
        return app;
    }
}
