using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What Microcks holds of one API name (FR-104): the versions it holds and, read when an example asks for it, what it holds
/// of each. It tells where each delivered example of the API stands, joined by its version, operation and name (Q1 of
/// EP-001-S12).
/// </summary>
public sealed class ApiInMicrocks
{
    private static readonly Comparer<NumberedVersion?> Ranking = Comparer<NumberedVersion?>.Create((one, other) => one!.CompareTo(other!));

    private readonly IReadOnlyList<ApiVersion> versions;
    private readonly Func<ApiVersion, MicrocksExamples> examplesOf;

    public ApiInMicrocks(IReadOnlyList<ApiVersion> versions, Func<ApiVersion, MicrocksExamples> examplesOf)
    {
        this.versions = versions;
        this.examplesOf = examplesOf;
    }

    /// <summary>
    /// Where this delivered example stands: not yet imported in the most recent version Microcks holds when that one is later
    /// than its own and does not hold it, whatever its own version holds; otherwise as its own version holds it, not
    /// imported when Microcks does not hold that version.
    /// </summary>
    public ExampleInMicrocks StateOf(ExampleSubject subject)
    {
        var later = LaterThan(subject.Api.Version);
        if (later is not null && !examplesOf(later).Holds(subject.Key))
        {
            return ExampleInMicrocks.NotYetIn(later);
        }

        return versions.Contains(subject.Api.Version) ? examplesOf(subject.Api.Version).StateOf(subject.Key) : ExampleInMicrocks.NotImported;
    }

    /// <summary>
    /// The most recent version Microcks holds when it comes after this one, as the catalogue ranks them (dotted numbers);
    /// none when no version does or when this one is not written as dotted numbers.
    /// </summary>
    private ApiVersion? LaterThan(ApiVersion version)
    {
        var delivered = NumberedVersion.Of(version);
        return delivered is null
            ? null
            : versions.Select(held => (Held: held, Numbered: NumberedVersion.Of(held)))
                .Where(pair => pair.Numbered is not null && pair.Numbered.CompareTo(delivered) > 0)
                .OrderByDescending(pair => pair.Numbered, Ranking).Select(pair => pair.Held).FirstOrDefault();
    }
}
