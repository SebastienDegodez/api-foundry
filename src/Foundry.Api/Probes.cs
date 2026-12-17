using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Foundry.Api;

/// <summary>
/// Liveness and readiness probes, on the same paths and with the same answer shape as the Helm chart
/// expects, so that the Helm chart and Kubernetes keep working unchanged.
/// </summary>
internal static class Probes
{
    private const string Live = "live";
    private const string Ready = "ready";
    private const string Started = "started";

    public static IServiceCollection AddFoundryProbes(this IServiceCollection services)
    {
        // Stryker disable once String : the name of the check, which the answer never lists (its checks are always [])
        services.AddHealthChecks()
            .AddCheck("alive", () => HealthCheckResult.Healthy(), [Live, Ready, Started]);
        return services;
    }

    public static WebApplication MapFoundryProbes(this WebApplication app)
    {
        app.MapHealthChecks("/q/health", Options(_ => true)).AllowAnonymous();
        app.MapHealthChecks("/q/health/live", Options(check => check.Tags.Contains(Live))).AllowAnonymous();
        app.MapHealthChecks("/q/health/ready", Options(check => check.Tags.Contains(Ready))).AllowAnonymous();
        app.MapHealthChecks("/q/health/started", Options(check => check.Tags.Contains(Started))).AllowAnonymous();
        return app;
    }

    private static HealthCheckOptions Options(Func<HealthCheckRegistration, bool> predicate) => new()
    {
        Predicate = predicate,
        ResponseWriter = WriteStatus,
        ResultStatusCodes =
        {
            [HealthStatus.Healthy] = StatusCodes.Status200OK,
            [HealthStatus.Degraded] = StatusCodes.Status200OK,
            [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable,
        },
    };

    private static Task WriteStatus(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        var status = report.Status == HealthStatus.Unhealthy ? "DOWN" : "UP";
        return context.Response.WriteAsync($$"""{"status":"{{status}}","checks":[]}""", context.RequestAborted);
    }
}
