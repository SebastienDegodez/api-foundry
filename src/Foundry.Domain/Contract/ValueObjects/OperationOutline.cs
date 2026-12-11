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

    /// <summary>
    /// The statuses of the client errors its traits make expected and it does not declare, written as is or as their range
    /// (<c>4XX</c>), in status order (E1.9).
    /// </summary>
    public IEnumerable<string> UndeclaredErrors() => Declaration.Traits.ExpectedErrors().Where(status => !Responses().Declare(status));
}
