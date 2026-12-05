using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The marks of a contract, in contract order (E1.18).</summary>
public sealed record ContractMarks(ValueList<ContractMark> Values)
{
    public static ContractMarks None() => new([]);

    /// <summary>The places of the marks of this kind, in contract order.</summary>
    public IReadOnlyList<Location> Of(MarkKind kind) => [.. Values.Where(mark => mark.Kind == kind).Select(mark => mark.Location)];
}
