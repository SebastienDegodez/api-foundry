namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// An operation of a contract a client can be generated for (EP-004-S04 Q3): its <c>operationId</c>, the name
/// <c>--ops</c> and <c>foundry call</c> take (<c>refunds.create</c>), none for one only a filter names, and where it answers.
/// </summary>
public sealed record ClientOperation(ClientOperationId? Id, OperationAddress Address)
{
    /// <summary>The filter of Kiota that keeps it alone, its path then its method: <c>/payments/{paymentId}/refunds#POST</c>.</summary>
    internal OperationFilter Filter() => new(Address.Path + "#" + Address.Method);
}
