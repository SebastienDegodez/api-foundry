namespace Foundry.Domain.ClientGeneration;

/// <summary>Where an operation answers: its path and its method, <c>/orders/{orderId}</c> and <c>GET</c> (FR-505).</summary>
public sealed record OperationAddress(string Path, string Method)
{
    /// <summary>The address a key of the portal writes, <c>GET /orders/{orderId}</c>.</summary>
    public static OperationAddress Of(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        var space = key.IndexOf(' ', StringComparison.Ordinal);
        return space < 0 ? new OperationAddress(key, string.Empty) : new OperationAddress(key[(space + 1)..], key[..space]);
    }
}
