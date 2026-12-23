namespace Foundry.Domain.ClientGeneration;

/// <summary>Where an operation answers: its path and its method, <c>/orders/{orderId}</c> and <c>GET</c> (FR-505).</summary>
public sealed record OperationAddress(string Path, string Method)
{
    /// <summary>The address a key of the portal writes, <c>GET /orders/{orderId}</c>; one without a method is a path alone.</summary>
    public static OperationAddress Of(string key)
    {
        var space = key.IndexOf(' ', StringComparison.Ordinal);
        return new OperationAddress(key[(space + 1)..], key[..Math.Max(space, 0)]);
    }
}
