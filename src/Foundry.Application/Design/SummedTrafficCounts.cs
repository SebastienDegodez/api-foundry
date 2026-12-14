using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Design;

/// <summary>
/// Read model of <see cref="SumTrafficCountsUseCase"/> (FR-102, FR-103, NFR-02): when the counts of every replica of a team
/// space were summed, the window they cover (the team's retention, or less when they count since later), and for each
/// API counted its operations: their calls, the calls each declared body field appears in and the calls of each
/// divergence. Names and numbers only, never a value; in a stable order, so that two sums of the same counts are equal and
/// the team space lists the fields and divergences of an operation the same way whichever replica counted them first.
/// </summary>
public sealed record SummedTrafficCounts(DateTimeOffset CountedAt, TimeSpan Window, ValueList<SummedTrafficCounts.ApiCounts> Apis)
{
    /// <summary>That sum, dated, with the window it covers within that retention.</summary>
    public static SummedTrafficCounts Of(DateTimeOffset countedAt, RetentionPeriod retention, TrafficSum sum)
    {
        var summed = new Summed();
        sum.RecordTo(summed);
        return new(countedAt, retention.Window(countedAt, summed.CountingSince()), summed.Apis());
    }

    /// <summary>Whether it holds the same counts and window as another, whenever summed.</summary>
    public bool Same(SummedTrafficCounts other) => this with { CountedAt = other.CountedAt } == other;

    /// <summary>The counts of that API; none when nothing was counted of it.</summary>
    public ApiCounts? Of(ApiIdentity api) =>
        Apis.FirstOrDefault(counted => counted.ApiName == api.Name.Value && counted.ApiVersion == api.Version.Value);

    /// <summary>The operations of one API counted.</summary>
    public sealed record ApiCounts(string ApiName, string ApiVersion, ValueList<OperationCounted> Operations)
    {
        /// <summary>The counts of that operation; none when no call of it was counted.</summary>
        public OperationCounted? Of(OperationKey operation) => Operations.FirstOrDefault(counted => counted.Operation == operation.Value);
    }

    /// <summary>One operation: its calls, the calls each declared body field appears in, the calls of each divergence.</summary>
    public sealed record OperationCounted(string Operation, int Calls, ValueList<FieldCounted> Fields, ValueList<DivergenceCounted> Divergences);

    /// <summary>A declared body field: its part (<c>request</c> or a status), its path and the calls it appears in.</summary>
    public sealed record FieldCounted(string Part, ValueList<string> Path, int Calls);

    /// <summary>A divergence: its part, its location, its path, the rule of <c>diff.classifier v1</c> that found it, and its calls.</summary>
    public sealed record DivergenceCounted(string Part, string Location, ValueList<string> Path, string Rule, int Calls);
    /// <summary>The sum as it tells itself: since when it counts and, by API, its operations.</summary>
    private sealed class Summed : ITrafficSumRecording
    {
        private readonly Dictionary<ApiIdentity, Counted> apis = [];
        private DateTimeOffset? since;

        public void Since(CountingSince since) => this.since = since.Start;

        /// <summary>The sum of a team space keeps no hour of an API: its window starts when the counts start (<c>Since</c>).</summary>
        public void LastHour(ApiIdentity api, CountedHour hour)
        {
        }

        public ITrafficCountsRecording Api(ApiIdentity api)
        {
            if (!apis.TryGetValue(api, out var counted))
            {
                apis[api] = counted = new Counted();
            }

            return counted;
        }

        public DateTimeOffset? CountingSince() => since;

        // Stryker disable once Linq : any order the counts do not decide makes two sums of the same counts equal (Same); the team space finds an API by its name and version, never by its place
        public ValueList<ApiCounts> Apis() =>
        [
            .. apis.Select(api => new ApiCounts(api.Key.Name.Value, api.Key.Version.Value, api.Value.Operations()))
                .OrderBy(api => api.ApiName, StringComparer.Ordinal)
                .ThenBy(api => api.ApiVersion, StringComparer.Ordinal),
        ];
    }

    /// <summary>The counts of one API as they tell themselves, gathered by operation.</summary>
    private sealed class Counted : ITrafficCountsRecording
    {
        private readonly Dictionary<OperationKey, int> calls = [];
        private readonly List<(OperationKey Operation, FieldCounted Field)> fields = [];
        private readonly List<(OperationKey Operation, DivergenceCounted Divergence)> divergences = [];

        public void Operation(OperationKey operation, CallCount calls) => this.calls[operation] = calls.Value;

        public void Field(OperationKey operation, BodyFieldPlace field, CallCount calls) =>
            fields.Add((operation, new FieldCounted(field.Part, field.Path.Names, calls.Value)));

        public void Divergence(OperationKey operation, DivergenceKey divergence, CallCount calls)
        {
            var place = divergence.Place;
            divergences.Add((operation, new DivergenceCounted(
                place.Part, place.Field.Location.Identifier(), place.Field.Names.Names, divergence.Rule.Identifier(), calls.Value)));
        }

        /// <summary>The traffic counts of the team space do not show who called an operation: the operation page does (FR-303).</summary>
        public void Caller(OperationKey operation, CallerName caller, CallCount calls)
        {
        }

        // Stryker disable once Linq : any order the counts do not decide makes two sums of the same counts equal (Same); the team space finds an operation by its key, never by its place
        public ValueList<OperationCounted> Operations() =>
        [
            .. calls.Select(operation => new OperationCounted(operation.Key.Value, operation.Value, Fields(operation.Key), Divergences(operation.Key)))
                .OrderBy(operation => operation.Operation, StringComparer.Ordinal),
        ];

        /// <summary>The fields of that operation as the team space lists them: by part, then by path.</summary>
        private ValueList<FieldCounted> Fields(OperationKey operation) =>
        [
            .. fields
                .Where(field => field.Operation == operation)
                .Select(field => field.Field)
                .OrderBy(field => field.Part, StringComparer.Ordinal)
                .ThenBy(field => string.Join('.', field.Path), StringComparer.Ordinal),
        ];

        /// <summary>The divergences of that operation as the team space lists them: by part, location, path, then rule.</summary>
        private ValueList<DivergenceCounted> Divergences(OperationKey operation) =>
        [
            .. divergences
                .Where(divergence => divergence.Operation == operation)
                .Select(divergence => divergence.Divergence)
                .OrderBy(divergence => divergence.Part, StringComparer.Ordinal)
                .ThenBy(divergence => divergence.Location, StringComparer.Ordinal)
                .ThenBy(divergence => string.Join('.', divergence.Path), StringComparer.Ordinal)
                .ThenBy(divergence => divergence.Rule, StringComparer.Ordinal),
        ];
    }
}
