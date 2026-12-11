using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Read model of <see cref="SumTrafficCountsUseCase"/> (FR-102, FR-103, NFR-02): when the counts of every replica of a team
/// space were summed, the window they cover (the team's retention, or less when they count since later, Q2), and for each
/// API counted its operations: their calls, the calls each declared body field appears in and the calls of each
/// divergence. Names and numbers only, never a value; in a stable order, so that two sums of the same counts are equal.
/// </summary>
public sealed record SummedTrafficCounts(DateTimeOffset CountedAt, TimeSpan Window, ValueList<SummedTrafficCounts.ApiCounts> Apis)
{
    /// <summary>That sum, dated, with the window it covers.</summary>
    public static SummedTrafficCounts Of(DateTimeOffset countedAt, TimeSpan window, TrafficSum sum) =>
        new(countedAt, window, [.. sum.Apis()
            .Select(api => new ApiCounts(api.Key.Name.Value, api.Key.Version.Value, Operations(api.Value)))
            .OrderBy(api => api.ApiName, StringComparer.Ordinal)
            .ThenBy(api => api.ApiVersion, StringComparer.Ordinal)]);

    /// <summary>Whether it holds the same counts and window as another, whenever summed.</summary>
    public bool Same(SummedTrafficCounts other) => this with { CountedAt = other.CountedAt } == other;

    /// <summary>The counts of that API; none when nothing was counted of it.</summary>
    public ApiCounts? Of(ApiIdentity api) =>
        Apis.FirstOrDefault(counted => counted.ApiName == api.Name.Value && counted.ApiVersion == api.Version.Value);

    private static ValueList<OperationCounted> Operations(OperationCounts counts)
    {
        var entries = counts.Entries();
        return [.. entries
            .Where(entry => entry.Key is CountedOperation)
            .Select(entry => Operation(entry.Key.Operation, entry.Value.Value, entries.Where(counted => counted.Key.Operation == entry.Key.Operation)))
            .OrderBy(operation => operation.Operation, StringComparer.Ordinal)];
    }

    private static OperationCounted Operation(OperationKey operation, int calls, IEnumerable<KeyValuePair<ICountedTraffic, CallCount>> entries)
    {
        var counted = entries.ToList();
        return new OperationCounted(
            operation.Value,
            calls,
            [.. counted
                .Where(entry => entry.Key is CountedField)
                .Select(entry => Field(((CountedField)entry.Key).Field, entry.Value.Value))
                .OrderBy(field => field.Part, StringComparer.Ordinal)
                .ThenBy(field => string.Join('.', field.Path), StringComparer.Ordinal)],
            [.. counted
                .Where(entry => entry.Key is CountedDivergence)
                .Select(entry => Divergence(((CountedDivergence)entry.Key).Divergence, entry.Value.Value))
                .OrderBy(divergence => divergence.Part, StringComparer.Ordinal)
                .ThenBy(divergence => divergence.Location, StringComparer.Ordinal)
                .ThenBy(divergence => string.Join('.', divergence.Path), StringComparer.Ordinal)
                .ThenBy(divergence => divergence.Rule, StringComparer.Ordinal)]);
    }

    private static FieldCounted Field(DivergencePlace field, int calls) => new(field.Part, field.Field.Names.Names, calls);

    private static DivergenceCounted Divergence(DivergenceKey divergence, int calls)
    {
        var place = divergence.Place;
        return new DivergenceCounted(place.Part, place.Field.Location.Identifier(), place.Field.Names.Names, divergence.Rule.Identifier(), calls);
    }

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
}
