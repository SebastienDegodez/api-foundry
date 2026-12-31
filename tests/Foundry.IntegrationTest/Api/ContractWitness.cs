using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// Holds what the host of a test answers against the contract of the HTTP API: the status is declared, and the JSON is what the contract says. A
/// difference is thrown at the test that met it, which then fails and names it; a host reached by its port answers it as a failure (500).
/// </summary>
internal sealed class ContractWitness : IStartupFilter
{
    private static readonly Lazy<DeclaredOperations> Contract = new(() => DeclaredOperations.Read(FoundryContract.Path));

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(WitnessAsync);
        next(app);
    };

    private static async Task WitnessAsync(HttpContext context, RequestDelegate next)
    {
        if (Contract.Value.Of(context.Request.Method, context.Request.Path) is not { } operation)
        {
            await next(context);
            return;
        }

        var client = context.Response.Body;
        using var answer = new MemoryStream();
        context.Response.Body = answer;
        try
        {
            await next(context);
        }
        finally
        {
            context.Response.Body = client;
        }

        // A caller who left reads no answer, whatever its status.
        if (!context.RequestAborted.IsCancellationRequested && operation.Difference(context.Response.StatusCode, context.Response.ContentType, answer.ToArray()) is { } difference)
        {
            throw new ContractDifferenceException(difference);
        }

        answer.Position = 0;
        await answer.CopyToAsync(client, context.RequestAborted);
    }
}

/// <summary>How a host of a test is held against the contract.</summary>
internal static class WitnessedHost
{
    internal static IWebHostBuilder WitnessTheContract(this IWebHostBuilder builder) =>
        builder.ConfigureTestServices(services => services.AddTransient<IStartupFilter, ContractWitness>());
}

/// <summary>Foundry and its contract differ.</summary>
internal sealed class ContractDifferenceException(string difference) : Exception("The contract of the HTTP API does not say what Foundry does: " + difference);
