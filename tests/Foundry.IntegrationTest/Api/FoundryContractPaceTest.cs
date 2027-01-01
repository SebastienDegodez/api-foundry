using Foundry.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>The contract of the HTTP API says how often a caller may change something, or an agent call, and when to ask again (#1053), for exactly the operations <see cref="WriteLimit"/> counts.</summary>
public sealed class FoundryContractPaceTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private static readonly string[] Pace = ["Retry-After", "RateLimit", "RateLimit-Policy"];
    private static readonly string[] Waits = ["429", "503"];
    private static readonly FoundryContract Contract = FoundryContract.Read();

    [Fact]
    public void The_operations_that_tell_the_pace_of_the_changes_are_those_the_host_counts()
    {
        var counted = Served().Where(one => one.Method != "GET" && one.Route.Metadata.GetMetadata<IAllowAnonymous>() is null).Select(Name)
            .Union(PersonalTokenRoutes.AllOfAgents.Where(route => route.Contains(" /api/", StringComparison.Ordinal)));
        var told = Served().Where(one => !Pace.Except(Contract.HeadersOf(one.Method, one.Path, "429")).Any()).Select(Name);

        Assert.Equal(counted.Order(StringComparer.Ordinal), told.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_operations_open_to_anyone_that_answer_themselves_tell_a_client_that_asks_too_often_to_wait()
    {
        var silent = Served().Where(one => one.Method == "GET" && one.Route.Metadata.GetMetadata<IAllowAnonymous>() is not null && Contract.AnswerOf(one.Method, one.Path, "429") is null).Select(Name);

        Assert.Empty(silent);
    }

    [Fact]
    public void Each_operation_that_may_ask_to_wait_says_how_long()
    {
        var silent = Served().SelectMany(one => Waits
            .Where(status => Contract.AnswerOf(one.Method, one.Path, status) is not null && !Contract.HeadersOf(one.Method, one.Path, status).Contains("Retry-After"))
            .Select(status => $"{Name(one)}: {status}"));

        Assert.Empty(silent);
    }

    private static string Name(ServedOperation one) => $"{one.Method} {one.Path}";

    private IReadOnlyList<ServedOperation> Served() =>
    [
        .. from route in host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
           from method in route.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? []
           let one = new ServedOperation(method, route)
           where one.Path.StartsWith("/api/", StringComparison.Ordinal)
           select one,
    ];

    private sealed record ServedOperation(string Method, RouteEndpoint Route)
    {
        internal string Path => "/" + Route.RoutePattern.RawText!.Trim('/');
    }
}
