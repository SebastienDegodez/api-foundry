namespace Foundry.Domain.Contract;

/// <summary>One operation of a contract: where it is and what it declares (E1.9).</summary>
public sealed record OperationOutline(Location Location, OperationDeclaration Declaration)
{
    /// <summary>An operation without trait.</summary>
    public OperationOutline(Location location, DeclaredResponses responses)
        : this(location, new OperationDeclaration(responses, OperationTraits.None()))
    {
    }

    public DeclaredResponses Responses() => Declaration.Responses;

    public bool Has(OperationTrait trait) => Declaration.Traits.Has(trait);
}
