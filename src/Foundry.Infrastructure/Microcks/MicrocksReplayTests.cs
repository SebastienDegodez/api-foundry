using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads, through Microcks' REST API and with reads only, the last replay test the team's CI launched against the mock of a
/// version replayed (FR-302, EP-003-S05): the Anti-Corruption Layer that turns the service of that version
/// (<c>GET /api/services/{name}:{version}</c>, <c>404 Not Found</c> when Microcks does not hold it) and its tests
/// (<c>GET /api/tests/service/{id}</c>, one page of the most recent) into <see cref="MicrocksReplayTest"/>. Microcks keeps
/// no name on a test: a replay test is named by the header <see cref="NameHeader"/> its CI sets for every operation
/// (<c>operationsHeaders.globals</c>). The most recent finished test of that name is read; a test still running, or of
/// another name, is not. It keeps the name of each request and whether it passed, never the message of Microcks nor a value
/// (NFR-02), and launches no test. None without a Microcks to read; a Microcks that does not answer is the catalogue's
/// <see cref="CatalogueMicrocksUnavailableException"/>.
/// </summary>
internal sealed class MicrocksReplayTests(MicrocksReads? reads) : IReplayTestsGateway
{
    /// <summary>The header that names a replay test, set by the team's CI for every operation of the test.</summary>
    internal const string NameHeader = "X-Foundry-Test-Name";

    private const int PageSize = 100;

    private static readonly long EarliestMilliseconds = DateTimeOffset.MinValue.ToUnixTimeMilliseconds();
    private static readonly long LatestMilliseconds = DateTimeOffset.MaxValue.ToUnixTimeMilliseconds();

    public async ValueTask<MicrocksReplayTest?> LastAsync(ApiIdentity replayed, string name, CancellationToken cancellationToken)
    {
        if (reads is null)
        {
            return null;
        }

        try
        {
            var service = await reads.GetOrNoneAsync(
                "/api/services/" + Uri.EscapeDataString(replayed.Name.Value + ":" + replayed.Version.Value) + "?messages=false", cancellationToken).ConfigureAwait(false);
            if (service?.Path("id").AsText(string.Empty) is not { Length: > 0 } id)
            {
                return null;
            }

            var tests = await reads.GetAsync($"/api/tests/service/{Uri.EscapeDataString(id)}?page=0&size={PageSize}", cancellationToken).ConfigureAwait(false);
            return LastNamed(tests, name);
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueMicrocksUnavailableException(unavailable);
        }
    }

    /// <summary>The most recent finished test named <paramref name="name"/> of a page of tests; none when none is.</summary>
    internal static MicrocksReplayTest? LastNamed(JsonTree tests, string name) =>
        tests.Elements()
            .Where(test => !test.Path("inProgress").AsBoolean(false) && IsNamed(test, name))
            .Select(Run)
            .OfType<MicrocksReplayTest>()
            .OrderByDescending(test => test.LaunchedAt)
            .FirstOrDefault();

    /// <summary>Whether the CI named this test so: the header <see cref="NameHeader"/> of every operation carries the name.</summary>
    private static bool IsNamed(JsonTree test, string name) =>
        test.Path("operationsHeaders").Path("globals").Elements().Any(header =>
            string.Equals(header.Path("name").AsText(string.Empty), NameHeader, StringComparison.OrdinalIgnoreCase)
            && header.Path("values").Elements().Any(value => value.AsText(string.Empty) == name));

    /// <summary>A finished test: when it was launched and each request it replayed, by operation; none without a readable date.</summary>
    private static MicrocksReplayTest? Run(JsonTree test)
    {
        var milliseconds = test.Path("testDate").AsLong(long.MinValue);
        if (milliseconds < EarliestMilliseconds || milliseconds > LatestMilliseconds)
        {
            return null;
        }

        return new MicrocksReplayTest(DateTimeOffset.FromUnixTimeMilliseconds(milliseconds),
        [
            .. test.Path("testCaseResults").Elements().SelectMany(operation => operation.Path("testStepResults").Elements()
                .Where(step => step.Path("requestName").AsText(string.Empty).Length > 0)
                .Select(step => new MicrocksReplayStep(operation.Path("operationName").AsText(string.Empty), step.Path("requestName").AsText(), step.Path("success").AsBoolean(false)))),
        ]);
    }
}
