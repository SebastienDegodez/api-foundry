using Foundry.Application.Design;
using System.Globalization;
using Foundry.Application.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The host of the traffic routes (EP-014-S06) as it runs: the test team folders on disk, its journals in a folder of
/// its own, no Microcks and no forge configured (so Microcks is a source that did not answer).
/// </summary>
public class TrafficHost : FoundryHost;

/// <summary>
/// The same host whose contract sources answer: Microcks holds no API, so the HAR import reads the hosts of no contract
/// instead of refusing; it reads HAR files of 5000 bytes at most (not a power of two, so that no size in MiB reads 0 by
/// overflow).
/// </summary>
public class TrafficSourcesHost : TrafficHost
{
    public const int MaxHarFileSize = 5000;

    protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string> { ["foundry.har.max-file-size"] = "5000" };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services => services.AddSingleton<IMicrocksContractsGateway, EmptyMicrocks>());
    }

    private sealed class EmptyMicrocks : IMicrocksContractsGateway
    {
        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(ContractOf(api));

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        /// <summary>Its REST APIs: the double serves no Events nor GraphQL API.</summary>

        public static IReadOnlyList<ImportedApi> ImportedApis() => [];

        public static ContractDocument? ContractOf(ApiIdentity api) => null;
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

/// <summary>One call a service answered, as its Collector exports it, in the trace it names when it names one.</summary>
public sealed record TrafficCall(string Method, string Path, int Status, string? ResponseBody)
{
    public string? Trace { get; init; }

    public string? RequestBody { get; init; }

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

        if (RequestBody is { } sent)
        {
            attributes["http.request.body.content"] = sent;
        }

        if (Trace is { } trace)
        {
            attributes[SpanAttributes.Trace] = trace;
        }

        return new Span(SpanKind.Server, new SpanAttributes(attributes));
    }
}
