using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.Traffic;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The host of the traffic routes (EP-014-S06) as it runs: the test team folders on disk, no Microcks and no forge
/// configured, and each adapter not ported yet a placeholder that fails closed: the first launches (so the repository a
/// team declared is a source that did not answer), the path decisions journal (no decision, a decision 501), the traffic
/// mappings (none) and the contract change journal (the update's pull request 501).
/// </summary>
public class TrafficHost : FoundryHost;

/// <summary>
/// The same host whose contract sources answer: Microcks holds no API, and no team declared a repository at its first
/// launch, so the HAR import reads the hosts of no contract instead of refusing; and whose path decisions are kept in
/// memory, so that a confirmed pattern makes an operation of the contract from traffic.
/// </summary>
public sealed class TrafficSourcesHost : TrafficHost
{
    protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string> { ["foundry.har.max-file-size"] = "4096" };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IMicrocksContractsGateway, EmptyMicrocks>();
            services.AddSingleton<ITeamSetupsGateway, NoSetups>();
            services.AddSingleton<IPathDecisionJournalGateway, InMemoryPathDecisions>();
        });
    }

    private sealed class EmptyMicrocks : IMicrocksContractsGateway
    {
        public IReadOnlyList<ImportedApi> ImportedApis() => [];

        public ContractDocument? ContractOf(ApiIdentity api) => null;
    }

    private sealed class InMemoryPathDecisions : IPathDecisionJournalGateway
    {
        private readonly List<(TeamSpaceId TeamSpace, PathPatternDecided Decided)> decisions = [];

        public void Record(TeamSpaceId teamSpaceId, PathPatternDecided decided)
        {
            lock (decisions)
            {
                decisions.Add((teamSpaceId, decided));
            }
        }

        public IReadOnlyList<PathPatternDecided> Decisions(TeamSpaceId teamSpaceId)
        {
            lock (decisions)
            {
                return [.. decisions.Where(decision => decision.TeamSpace == teamSpaceId).Select(decision => decision.Decided)];
            }
        }
    }

    private sealed class NoSetups : ITeamSetupsGateway
    {
        public SetupState State(TeamSpaceId teamSpaceId) => SetupState.FirstLaunch;

        public TeamSetup? Setup(TeamSpaceId teamSpaceId) => null;

        public void Record(TeamSpaceId teamSpaceId, TeamSetup setup) => throw new InvalidOperationException("no first launch in these tests");
    }
}

/// <summary>The traffic a test gives a host.</summary>
public static class TrafficSeeds
{
    private static readonly DateTimeOffset Received = DateTimeOffset.UtcNow;

    /// <summary>Keeps one export of these calls of that service in the team space's exchange log, as the OTLP reception keeps it.</summary>
    public static void Export(this FoundryHost host, string teamSpace, string service, params TrafficCall[] calls) =>
        host.Services.GetRequiredService<IExchangeLog>().Append(new TeamSpaceId(teamSpace),
            new ReceivedTraffic(Received, new Spans([.. calls.Select(call => call.Span(service))]).Receive(BodyAttributes.Standard())));
}

/// <summary>One call a service answered, as its Collector exports it.</summary>
public sealed record TrafficCall(string Method, string Path, int Status, string? ResponseBody)
{
    public static TrafficCall Get(string path, string responseBody) => new("GET", path, 200, responseBody);

    internal Span Span(string service)
    {
        var attributes = new Dictionary<string, string>
        {
            ["http.request.method"] = Method,
            ["url.path"] = Path,
            ["http.response.status_code"] = Status.ToString(CultureInfo.InvariantCulture),
            [SpanAttributes.Service] = service,
            ["http.response.header.content-type"] = "application/json",
        };
        if (ResponseBody is { } body)
        {
            attributes["http.response.body.content"] = body;
        }

        return new Span(SpanKind.Server, new SpanAttributes(attributes));
    }
}
