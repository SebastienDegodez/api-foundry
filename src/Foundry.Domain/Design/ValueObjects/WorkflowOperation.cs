using Foundry.Domain.SharedKernel;
namespace Foundry.Domain.Design;

/// <summary>
/// One operation of the contract, by its key (<c>GET /orders/{orderId}</c>), and what a workflow step needs of it.
/// </summary>
public sealed record WorkflowOperation(OperationKey Key, OperationFacts Facts)
{
    internal string? Identifier() => Facts.Address.Identifier;

    internal IReadOnlyList<DeclaredParameter> Parameters() => Facts.Address.Parameters.Parameters;

    internal SuccessStatus? Success() => Facts.Behaviour.Answer.Success;

    internal IReadOnlyList<EnumeratedField> Fields() => Facts.Behaviour.Answer.Terms.Fields.Fields;

    internal IReadOnlyList<ContractLink> Links() => Facts.Behaviour.Answer.Terms.Links.Links;

    internal IReadOnlyList<NamedExample> Examples() => Facts.Behaviour.Examples.Examples;

    /// <summary>Whether a link of another operation leads here.</summary>
    internal bool TargetedBy(ContractLink link) =>
        (link.Target.Identifier is { } target && Identifier() is { } own && target == own)
        || Key.Equals(link.Target.Operation);
}
