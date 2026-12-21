namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// An operation of a contract a client can be generated for (EP-004-S04 Q3): its <c>operationId</c>, the name
/// <c>--ops</c> and <c>foundry call</c> take (<c>refunds.create</c>), and the filter of Kiota that keeps it alone, its path
/// then its method (<c>/payments/{paymentId}/refunds#POST</c>).
/// </summary>
public sealed record ClientOperation(ClientOperationId Id, OperationFilter Filter)
{
    /// <summary>The operation of that <c>operationId</c>, at that path, by that method as the contract writes it (<c>POST</c>).</summary>
    public static ClientOperation Of(string id, string path, string method) => new(new ClientOperationId(id), new OperationFilter(path + "#" + method));
}
