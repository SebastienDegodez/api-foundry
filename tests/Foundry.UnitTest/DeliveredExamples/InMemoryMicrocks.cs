using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.DeliveredExamples;

/// <summary>
/// In-memory Microcks of the acceptance tests (an external gateway, kept in memory by an exception declared in the test
/// plan; the adapter itself is proven against a real Microcks in Foundry.IntegrationTest): the examples it imported for each
/// API version and the finished tests that replayed them; once stopped, every read is <see cref="MicrocksUnavailableException"/>.
/// </summary>
internal sealed class InMemoryMicrocks : IMicrocksExamplesGateway
{
    private readonly Dictionary<ApiIdentity, List<ReviewItemKey>> imported = [];
    private readonly Dictionary<ApiIdentity, List<MicrocksTestRun>> tests = [];
    private bool stopped;

    public void Import(ApiIdentity api, IEnumerable<ReviewItemKey> examples) => Of(imported, api).AddRange(examples);

    public void Replay(ApiIdentity api, ReviewItemKey example, TestOutcome outcome, DateTimeOffset at) =>
        Of(tests, api).Add(new MicrocksTestRun(at, [new ExampleReplay(example, outcome)]));

    public void Stop() => stopped = true;

    public IReadOnlyList<ApiVersion> VersionsOf(ApiName api) => Answer(() =>
        (IReadOnlyList<ApiVersion>)[.. imported.Keys.Where(identity => identity.Name == api).Select(identity => identity.Version)]);

    public MicrocksExamples ExamplesOf(ApiIdentity api) => Answer(() => imported.TryGetValue(api, out var examples)
        ? new MicrocksExamples([.. examples], [.. tests.GetValueOrDefault(api, [])])
        : MicrocksExamples.None);

    public ValueTask<IReadOnlyList<ApiVersion>> VersionsOfAsync(ApiName api, CancellationToken cancellationToken) => AnswerAsync(() => VersionsOf(api));

    public ValueTask<MicrocksExamples> ExamplesOfAsync(ApiIdentity api, CancellationToken cancellationToken) => AnswerAsync(() => ExamplesOf(api));

    private static ValueTask<T> AnswerAsync<T>(Func<T> read)
    {
        try
        {
            return ValueTask.FromResult(read());
        }
        catch (MicrocksUnavailableException unavailable)
        {
            return ValueTask.FromException<T>(unavailable);
        }
    }

    private T Answer<T>(Func<T> read) => stopped ? throw new MicrocksUnavailableException() : read();

    private static List<T> Of<T>(Dictionary<ApiIdentity, List<T>> lists, ApiIdentity api)
    {
        if (!lists.TryGetValue(api, out var kept))
        {
            kept = lists[api] = [];
        }

        return kept;
    }
}
