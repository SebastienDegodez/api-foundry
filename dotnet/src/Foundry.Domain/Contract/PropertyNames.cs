using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The names a contract writes, with each place, in contract order (E1.9).</summary>
public sealed record PropertyNames(ValueList<PropertyName> Values)
{
    /// <summary>The names written in several spellings, in order of first use; each with its first use of every spelling.</summary>
    public IReadOnlyList<NamingConflict> Conflicts() =>
        [.. FirstUses().GroupBy(name => name.Words()).Where(spellings => spellings.Count() > 1).Select(spellings => new NamingConflict([.. spellings]))];

    /// <summary>Each spelling once, at its first use, in contract order.</summary>
    public IReadOnlyList<PropertyName> FirstUses() => [.. Values.DistinctBy(name => name.Spelling)];
}
