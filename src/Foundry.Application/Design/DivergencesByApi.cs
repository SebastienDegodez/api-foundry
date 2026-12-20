using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The divergences of each API as the sums of the team spaces tell them, each judged by the decisions of the team space
/// whose sum tells it (E2.6): an API's last hour of counts is the latest any sum tells, and a divergence is accepted once
/// a team space that counted it ignored its rule for the API. The same counts are told operation by operation (EP-001-S24).
/// </summary>
internal sealed class DivergencesByApi
{
    private readonly Dictionary<ApiIdentity, ObservedApi> apis = [];

    /// <summary>Where the sum of a team space whose decisions are these is told.</summary>
    public ITrafficSumRecording DecidedBy(DivergenceDecisions decisions) => new DecidedSum(this, decisions);

    // Stryker disable once Linq : the catalogue finds an API by its name and version, never by its place
    public IReadOnlyList<PublishedApiDivergenceCount> Counts() => [.. apis.Select(api => api.Value.Count(api.Key))];

    private ObservedApi Of(ApiIdentity api)
    {
        if (!apis.TryGetValue(api, out var observed))
        {
            apis[api] = observed = new ObservedApi();
        }

        return observed;
    }

    /// <summary>The sum of one team space, told with its decisions.</summary>
    private sealed class DecidedSum(DivergencesByApi observed, DivergenceDecisions decisions) : ITrafficSumRecording
    {
        public void Since(CountingSince since)
        {
        }

        public void LastHour(ApiIdentity api, CountedHour hour) => observed.Of(api).Through(hour);

        public ITrafficCountsRecording Api(ApiIdentity api) => new DecidedApi(observed.Of(api), api, decisions);
    }

    /// <summary>The counts of one API in the sum of one team space: only its divergences matter.</summary>
    private sealed class DecidedApi(ObservedApi observed, ApiIdentity api, DivergenceDecisions decisions) : ITrafficCountsRecording
    {
        public void Operation(OperationKey operation, CallCount calls)
        {
        }

        public void Field(OperationKey operation, BodyFieldPlace field, CallCount calls)
        {
        }

        public void Divergence(OperationKey operation, DivergenceKey divergence, CallCount calls)
        {
            var point = new DivergencePoint(operation, divergence);
            observed.Found(point, decisions.IgnoresRuleOf(new DivergenceSubject(api, point)));
        }

        public void Caller(OperationKey operation, CallerName caller, CallCount calls)
        {
        }
    }

    /// <summary>The distinct divergences of one API, whether each is accepted, and its last hour of counts.</summary>
    private sealed class ObservedApi
    {
        /// <summary>Each distinct divergence found, and whether a team space that counted it accepted it.</summary>
        private readonly Dictionary<DivergencePoint, bool> found = [];
        private DateTimeOffset lastHour = DateTimeOffset.MinValue;

        // Stryker disable once Equality : two hours of the same start give the same last hour
        public void Through(CountedHour hour) => lastHour = hour.Start > lastHour ? hour.Start : lastHour;

        public void Found(DivergencePoint point, bool acceptedHere) => found[point] = found.GetValueOrDefault(point) || acceptedHere;

        public PublishedApiDivergenceCount Count(ApiIdentity api) => new(
            api,
            found.Keys.Count(point => point.Key.Rule.Impact == DivergenceImpact.Breaking),
            found.Keys.Count(point => point.Key.Rule.Impact == DivergenceImpact.NonBreaking),
            found.Values.Count(accepted => accepted),
            lastHour)
        {
            // Stryker disable once Linq : the page of the API finds an operation by its key, never by its place
            Operations = [.. found.GroupBy(divergence => divergence.Key.Operation).Select(OperationCount)],
        };

        /// <summary>The distinct divergences of one operation, breaking and non-breaking, and how many of them were accepted (EP-001-S24).</summary>
        private static PublishedOperationDivergenceCount OperationCount(IGrouping<OperationKey, KeyValuePair<DivergencePoint, bool>> operation) => new(
            operation.Key,
            operation.Count(divergence => divergence.Key.Key.Rule.Impact == DivergenceImpact.Breaking),
            operation.Count(divergence => divergence.Key.Key.Rule.Impact == DivergenceImpact.NonBreaking),
            operation.Count(divergence => divergence.Value));
    }
}
