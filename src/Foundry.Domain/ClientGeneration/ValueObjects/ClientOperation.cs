namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// An operation of a contract a client can be generated for (EP-004-S04 Q3): its <c>operationId</c>, the name
/// <c>--ops</c> and <c>foundry call</c> take (<c>refunds.create</c>), and the filter of Kiota that keeps it alone, its path
/// then its method (<c>/payments/{paymentId}/refunds#POST</c>).
/// </summary>
public sealed record ClientOperation
{
    public ClientOperation(string name, string path, string method)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
        Filter = path + "#" + method.ToUpperInvariant();
    }

    public string Name { get; }

    public string Filter { get; }
}
