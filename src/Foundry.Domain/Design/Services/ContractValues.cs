namespace Foundry.Domain.Design;

/// <summary>
/// Rank 1 of PRD §9, the contract: the value an enclosing declared example gives the field, then the schema's
/// example, then its first enumerated value.
/// </summary>
internal sealed class ContractValues : IValueSource
{
    public ValueRank Rank => ValueRank.Contract;

    public ResolvedValue? ValueOf(ValueField field) =>
        (field.Enclosing ?? field.Schema.Declared.First()) is { } value ? new ResolvedValue(value, ValueOrigin.Contract()) : null;
}
