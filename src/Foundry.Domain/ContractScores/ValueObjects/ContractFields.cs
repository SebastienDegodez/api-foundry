namespace Foundry.Domain.ContractScores;

/// <summary>A field or a parameter of a contract: whether the contract describes it, and its schema.</summary>
public sealed record ContractField(bool Described, FieldSchema Schema);

/// <summary>The fields and the parameters a contract declares, each where it is declared: a shared one counts once.</summary>
public sealed record ContractFields(IReadOnlyList<ContractField> All)
{
    /// <summary>Those the contract describes.</summary>
    internal Share Described() => Share.Of(All, field => field.Described);

    /// <summary>Those whose schema tells the permitted values.</summary>
    internal Share Precise() => Share.Of(All, field => field.Schema.IsPrecise());
}
