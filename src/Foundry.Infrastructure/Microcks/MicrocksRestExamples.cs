using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads, through Microcks' REST API and with reads only (FR-104, PRD §12), the examples Microcks imported for an API
/// version and the finished tests that replayed them: the Anti-Corruption Layer that turns the versions of an API of REST, of events or of GraphQL
/// (<c>GET /api/services</c>, listed once for each API name), its service and its messages, read by name and version
/// (<c>GET /api/services/{name}:{version}?messages=true</c>: the name of each request and response pair, or of each message sent (<c>eventMessage</c>), by operation;
/// <c>404 Not Found</c> when Microcks does not hold it) and its test results (<c>GET /api/tests/service/{id}</c>, the most recent first: the
/// instant each test was launched, <c>testDate</c>, and, per operation, whether each request it replayed succeeded) into
/// <see cref="MicrocksExamples"/>. It keeps the names of the examples, never their content (NFR-02), and launches no test.
/// A test still running is not read. The test results are read page after page, the most recent first, until every
/// imported example has its last test, at most <see cref="MostTestPages"/> pages of <see cref="PageSize"/> tests: an
/// example no test of the most recent ones replayed reads as never tested.
/// </summary>
internal sealed class MicrocksRestExamples : IMicrocksExamplesGateway
{
    private const int PageSize = 100;
    private const int MostTestPages = 20;

    /// <summary>The types of the services Foundry delivers examples to.</summary>
    private static readonly HashSet<string> Delivered = new(StringComparer.Ordinal) { "REST", "EVENT", MicrocksOperationKeys.GraphQl };

    private static readonly long EarliestMilliseconds = DateTimeOffset.MinValue.ToUnixTimeMilliseconds();
    private static readonly long LatestMilliseconds = DateTimeOffset.MaxValue.ToUnixTimeMilliseconds();

    private readonly MicrocksReads reads;

    public MicrocksRestExamples(Uri microcks, TimeSpan timeout, MicrocksServiceAccount serviceAccount)
    {
        reads = new MicrocksReads(microcks, timeout, serviceAccount);
    }

    public async ValueTask<IReadOnlyList<ApiVersion>> VersionsOfAsync(ApiName api, CancellationToken cancellationToken) =>
        VersionsIn(await DeliveredServicesAsync(cancellationToken).ConfigureAwait(false), api);

    private static IReadOnlyList<ApiVersion> VersionsIn(List<JsonTree> services, ApiName api) =>
        [.. services.Where(service => service.Path("name").AsText() == api.Value).Select(service => new ApiVersion(service.Path("version").AsText())).Distinct()];

    public async ValueTask<MicrocksExamples> ExamplesOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        var held = await reads.GetOrNoneAsync(ServicePath(api), cancellationToken).ConfigureAwait(false);
        if (ServiceIdentifier(held) is not { } identifier)
        {
            return MicrocksExamples.None;
        }

        List<ReviewItemKey> imported = [.. Imported(held!)];
        return new MicrocksExamples([.. imported], [.. await TestsOfAsync(new Tested(identifier, MicrocksOperationKeys.Of(held!.Path("service"))), imported, cancellationToken).ConfigureAwait(false)]);
    }

    private static string ServicePath(ApiIdentity api) =>
        "/api/services/" + Uri.EscapeDataString(api.Name.Value + ":" + api.Version.Value) + "?messages=true";

    /// <summary>The escaped identifier of the service Microcks holds; none when it holds no service Foundry delivers examples to of this name.</summary>
    private static string? ServiceIdentifier(JsonTree? held) =>
        held is not null && Delivered.Contains(held.Path("service").Path("type").AsText()) && held.Path("service").Path("id").AsText() is { Length: > 0 } identifier
            ? Uri.EscapeDataString(identifier)
            : null;

    /// <summary>The examples of a service's messages, by operation and name: the name of each request and response pair.</summary>
    private static IEnumerable<ReviewItemKey> Imported(JsonTree held)
    {
        var keys = MicrocksOperationKeys.Of(held.Path("service"));
        return held.Path("messagesMap").Properties()
            .SelectMany(operation => operation.Value.Elements().Select(pair => NameOf(pair)).Where(name => name.Length > 0)
                .SelectMany(name => Keys(keys, operation.Key, name)))
            .Distinct();
    }

    /// <summary>The name of a request and response pair: its own, else its request's; the one of the message for an event.</summary>
    private static string NameOf(JsonTree pair) =>
        pair.Path("name").AsText(string.Empty) is { Length: > 0 } name ? name
            : pair.Path("request").Path("name").AsText(pair.Path("eventMessage").Path("name").AsText(string.Empty));

    /// <summary>The finished tests of a service, the most recent first, until each imported example has one or the pages end.</summary>
    private async Task<List<MicrocksTestRun>> TestsOfAsync(Tested service, List<ReviewItemKey> imported, CancellationToken cancellationToken)
    {
        var runs = new List<MicrocksTestRun>();
        var waiting = imported.ToHashSet();
        for (var number = 0; number < MostTestPages; number++)
        {
            var page = (await reads.GetAsync(TestsPath(service.Identifier, number), cancellationToken).ConfigureAwait(false)).Elements().ToList();
            if (Last(runs, waiting, [.. page.Where(test => !test.Path("inProgress").AsBoolean(false)).Select(test => Run(test, service.Keys)).OfType<MicrocksTestRun>()]) || page.Count < PageSize)
            {
                break;
            }
        }

        return runs;
    }

    private static string TestsPath(string id, int number) => $"/api/tests/service/{id}?page={number}&size={PageSize}";

    /// <summary>Keeps the finished tests of a page; whether no imported example waits for its test any more.</summary>
    private static bool Last(List<MicrocksTestRun> runs, HashSet<ReviewItemKey> waiting, List<MicrocksTestRun> page)
    {
        runs.AddRange(page);
        waiting.ExceptWith(runs.SelectMany(run => run.Replays).Select(replay => replay.Example));
        return waiting.Count == 0;
    }

    /// <summary>A finished test: when it was launched and each request it replayed, by operation; none without a readable date.</summary>
    private static MicrocksTestRun? Run(JsonTree test, MicrocksOperationKeys keys)
    {
        var milliseconds = test.Path("testDate").AsLong(long.MinValue);
        if (milliseconds < EarliestMilliseconds || milliseconds > LatestMilliseconds)
        {
            return null;
        }

        return new MicrocksTestRun(DateTimeOffset.FromUnixTimeMilliseconds(milliseconds),
        [
            .. test.Path("testCaseResults").Elements().SelectMany(operation => operation.Path("testStepResults").Elements()
                .Where(step => step.Path("requestName").AsText(string.Empty).Length > 0)
                .SelectMany(step => Keys(keys, operation.Path("operationName").AsText(), step.Path("requestName").AsText())
                    .Select(key => new ExampleReplay(key, TestOutcomes.Of(step.Path("success").AsBoolean(false)))))),
        ]);
    }

    private async Task<List<JsonTree>> DeliveredServicesAsync(CancellationToken cancellationToken)
    {
        var all = new List<JsonTree>();
        var page = (await reads.GetAsync(ServicesPath(0), cancellationToken).ConfigureAwait(false)).Elements().ToList();
        var number = 1;
        while (page.Count == PageSize)
        {
            all.AddRange(page);
            page = [.. (await reads.GetAsync(ServicesPath(number), cancellationToken).ConfigureAwait(false)).Elements()];
            number++;
        }

        all.AddRange(page);
        return [.. all.Where(service => Delivered.Contains(service.Path("type").AsText()))];
    }

    private static string ServicesPath(int number) => $"/api/services?page={number}&size={PageSize}";

    private static IEnumerable<ReviewItemKey> Keys(MicrocksOperationKeys keys, string operation, string example) =>
        keys.Named(operation).Select(key => new ReviewItemKey(key, new ItemName(example)));

    /// <summary>A service whose tests are read: its escaped identifier and the keys of its operations.</summary>
    private sealed record Tested(string Identifier, MicrocksOperationKeys Keys);
}
