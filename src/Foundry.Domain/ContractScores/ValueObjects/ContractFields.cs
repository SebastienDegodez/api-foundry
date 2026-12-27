namespace Foundry.Domain.ContractScores;

/// <summary>A field or a parameter of a contract: whether the contract describes it, and its schema.</summary>
public sealed record ContractField(bool Described, FieldSchema Schema);

/// <summary>
/// The fields and the parameters a contract declares, each where it is declared, a shared one once; and how many of its JSON
/// contents declare no schema, so that nobody knows their fields.
/// </summary>
public sealed record ContractFields(IReadOnlyList<ContractField> All, int HiddenContents = 0)
{
    /// <summary>Those the contract describes.</summary>
    internal Share Described() => Share.Of(All, field => field.Described);

    /// <summary>
    /// Those whose schema tells the permitted values, out of them all and of the contents without schema: a contract that hides
    /// its fields never scores better than one that shows them.
    /// </summary>
    internal Share Precise() => Share.Of(All, field => field.Schema.IsPrecise()).WithUnmet(HiddenContents);
}
