using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// What the audit rules read of a contract (E1.9): the API it names and its body. Built only by the
/// <c>IContractOutlines</c> gateway, so no parser type reaches the rules.
/// </summary>
public sealed record ContractOutline(ApiIdentity Api, OutlineBody Body)
{
    public OperationOutlines Operations() => Body.Operations;

    public ContractReferences References() => Body.Facts.Terms.References;

    public PropertyNames Names() => Body.Facts.Terms.Names;

    /// <summary>The places of the marks of this kind (E1.18).</summary>
    public IReadOnlyList<Location> Marked(MarkKind kind) => Body.Facts.Marks.Of(kind);
}
