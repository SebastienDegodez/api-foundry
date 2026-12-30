using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>The facts one reading of a contract gives, in the order of the contract, within its budget.</summary>
internal sealed class ShapeSheet(ShapeBudget budget)
{
    private readonly List<ShapeFact> facts = [];
    private long characters;
    private long steps;

    internal IReadOnlyList<ShapeFact> Facts => facts;

    internal void Add(FactPlace place, FacetKind kind) => Add(new ShapeFact(place, Facet.Of(kind)));

    internal void Add(ShapeFact fact)
    {
        characters += fact.Facet.Value.Length + fact.Place.Segments.Sum(segment => (long)segment.Length);
        RefuseBeyond(facts.Count >= budget.Facts || characters > budget.Characters);
        facts.Add(fact);
    }

    /// <summary>Counts these parts looked at: a short text may name the same part again and again without giving a fact.</summary>
    internal void Step(int parts)
    {
        steps += parts;
        RefuseBeyond(steps > budget.Steps);
    }

    private static void RefuseBeyond(bool tooLarge)
    {
        if (tooLarge)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }
    }
}

/// <summary>What the shape of one contract may weigh: its facts, the characters of their places and values, and the parts looked at to find them.</summary>
internal sealed record ShapeBudget(long Facts, long Characters, long Steps)
{
    /// <summary>The bounds of an Events contract beside its facts: many times those of the largest one read.</summary>
    private const long MostCharacters = 20_000_000;

    private const long MostSteps = 5_000_000;

    private const int FactsPerCharacter = 4;
    private const int FactAllowance = 10_000;

    /// <summary>A budget of facts alone.</summary>
    internal static ShapeBudget OfFacts(long facts) => new(facts, long.MaxValue, long.MaxValue);

    internal static ShapeBudget OfEvents(string content, long factLimit) => new(FactsOf(content, factLimit), MostCharacters, MostSteps);

    /// <summary>Four facts per character of the text and an allowance, never beyond the limit of the instance.</summary>
    internal static long FactsOf(string content, long factLimit) => Math.Min((long)FactsPerCharacter * content.Length + FactAllowance, factLimit);
}
