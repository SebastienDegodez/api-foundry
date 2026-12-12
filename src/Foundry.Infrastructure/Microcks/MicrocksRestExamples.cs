using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads, through Microcks' REST API and with reads only (FR-104, PRD §12), the examples Microcks imported for an API
/// version and the finished tests that replayed them: the Anti-Corruption Layer that turns the versions of a REST API
/// (<c>GET /api/services</c>, listed once for each API name), a REST service and its messages, read by name and version
/// (<c>GET /api/services/{name}:{version}?messages=true</c>: the name of each request and response pair, by operation;
/// <c>404 Not Found</c> when Microcks does not hold it) and its test results (<c>GET /api/tests/service/{id}</c>, the most recent first: the
/// instant each test was launched, <c>testDate</c>, and, per operation, whether each request it replayed succeeded) into
/// <see cref="MicrocksExamples"/>. It keeps the names of the examples, never their content (NFR-02), and launches no test.
/// A test still running is not read. The test results are read page after page, the most recent first, until every
/// imported example has its last test, at most <see cref="MostTestPages"/> pages of <see cref="PageSize"/> tests: an
/// example no test of the most recent ones replayed reads as never tested.
/// </summary>
public sealed class MicrocksRestExamples : IMicrocksExamplesGateway
{
    private const int PageSize = 100;
    private const int MostTestPages = 20;
    private const string Rest = "REST";

    private static readonly long EarliestMilliseconds = DateTimeOffset.MinValue.ToUnixTimeMilliseconds();
    private static readonly long LatestMilliseconds = DateTimeOffset.MaxValue.ToUnixTimeMilliseconds();

    private readonly MicrocksReads reads;

    public MicrocksRestExamples(Uri microcks, TimeSpan timeout, MicrocksServiceAccount serviceAccount)
    {
        reads = new MicrocksReads(microcks, timeout, serviceAccount);
    }

    public IReadOnlyList<ApiVersion> VersionsOf(ApiName api) =>
        [.. RestServices().Where(service => service.Path("name").AsText() == api.Value).Select(service => new ApiVersion(service.Path("version").AsText())).Distinct()];

    public MicrocksExamples ExamplesOf(ApiIdentity api)
    {
        var held = reads.GetOrNone("/api/services/" + Uri.EscapeDataString(api.Name.Value + ":" + api.Version.Value) + "?messages=true");
        if (held is null || held.Path("service").Path("type").AsText() != Rest
            || held.Path("service").Path("id").AsText() is not { Length: > 0 } identifier)
        {
            return MicrocksExamples.None;
        }

        List<ReviewItemKey> imported = [.. Imported(held)];
        return new MicrocksExamples([.. imported], [.. TestsOf(Uri.EscapeDataString(identifier), imported)]);
    }

    /// <summary>The examples of a service's messages, by operation and name: the name of each request and response pair.</summary>
    private static IEnumerable<ReviewItemKey> Imported(JsonTree service) =>
        service.Path("messagesMap").Properties()
            .SelectMany(operation => operation.Value.Elements().Select(pair => NameOf(pair)).Where(name => name.Length > 0)
                .Select(name => Key(operation.Key, name)))
            .Distinct();

    /// <summary>The name of a request and response pair: its own, else its request's.</summary>
    private static string NameOf(JsonTree pair) =>
        pair.Path("name").AsText(string.Empty) is { Length: > 0 } name ? name : pair.Path("request").Path("name").AsText(string.Empty);

    /// <summary>The finished tests of a service, the most recent first, until each imported example has one or the pages end.</summary>
    private List<MicrocksTestRun> TestsOf(string id, List<ReviewItemKey> imported)
    {
        var runs = new List<MicrocksTestRun>();
        var waiting = imported.ToHashSet();
        for (var number = 0; number < MostTestPages; number++)
        {
            var page = reads.Get($"/api/tests/service/{id}?page={number}&size={PageSize}").Elements().ToList();
            runs.AddRange(page.Where(test => !test.Path("inProgress").AsBoolean(false)).Select(Run).OfType<MicrocksTestRun>());
            waiting.ExceptWith(runs.SelectMany(run => run.Replays).Select(replay => replay.Example));
            if (page.Count < PageSize || waiting.Count == 0)
            {
                break;
            }
        }

        return runs;
    }

    /// <summary>A finished test: when it was launched and each request it replayed, by operation; none without a readable date.</summary>
    private static MicrocksTestRun? Run(JsonTree test)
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
                .Select(step => new ExampleReplay(Key(operation.Path("operationName").AsText(), step.Path("requestName").AsText()),
                    TestOutcomes.Of(step.Path("success").AsBoolean(false))))),
        ]);
    }

    private List<JsonTree> RestServices()
    {
        var all = new List<JsonTree>();
        var page = reads.Get($"/api/services?page=0&size={PageSize}").Elements().ToList();
        for (var number = 1; page.Count == PageSize; number++)
        {
            all.AddRange(page);
            page = [.. reads.Get($"/api/services?page={number}&size={PageSize}").Elements()];
        }

        all.AddRange(page);
        return [.. all.Where(service => service.Path("type").AsText() == Rest)];
    }

    private static ReviewItemKey Key(string operation, string example) => new(new OperationKey(operation), new ItemName(example));
}
