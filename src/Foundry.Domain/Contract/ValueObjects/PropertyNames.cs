using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The names a contract writes, with each place, in contract order (E1.9), and those a request takes (E1.18).</summary>
public sealed record PropertyNames(ValueList<PropertyName> Values, ValueList<PropertyName> Taken)
{
    /// <summary>Names of a contract whose requests take none.</summary>
    public PropertyNames(ValueList<PropertyName> values)
        : this(values, [])
    {
    }

    /// <summary>The names a request takes, alone.</summary>
    public PropertyNames Inputs() => new(Taken, Taken);

    /// <summary>The names written in several spellings, in order of first use; each with its first use of every spelling.</summary>
    public IReadOnlyList<NamingConflict> Conflicts() =>
        [.. FirstUses().GroupBy(name => name.Words()).Where(spellings => spellings.Count() > 1).Select(spellings => new NamingConflict([.. spellings]))];

    /// <summary>Each spelling once, at its first use, in contract order.</summary>
    public IReadOnlyList<PropertyName> FirstUses() => [.. Values.DistinctBy(name => name.Spelling)];
}
