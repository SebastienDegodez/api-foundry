namespace Foundry.Domain.Design;

/// <summary>
/// One rank of the value resolution of PRD §9: the value it gives a field, if any, with its origin. Pure: what a
/// source needs (a seed, a dictionary, a scenario) is given to it when the chain is built. Later ranks (Gherkin #18,
/// dictionary #55, memory, AI) implement it.
/// </summary>
public interface IValueSource
{
    ValueRank Rank { get; }

    ResolvedValue? ValueOf(ValueField field);

    /// <summary>
    /// Its other values for the field, for a path parameter whose first value another example of its operation already
    /// took (PRD §5); none by default.
    /// </summary>
    IEnumerable<ResolvedValue> AlternativesOf(ValueField field) => [];

    /// <summary>
    /// The values it draws again for a path parameter that no number after the first value makes distinct (a declared
    /// pattern, a UUID), for an example nothing else tells apart (PRD §5): bounded, the same for the same seed; none by default.
    /// </summary>
    IEnumerable<ResolvedValue> DrawnAgain(ValueField field) => [];
}
