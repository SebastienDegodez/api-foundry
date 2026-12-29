namespace Foundry.Domain.Design;

/// <summary>
/// The host of a flow, observed (<c>server.address</c>) or declared by the label <c>foundry-service-host</c> (E2.4), as
/// two hosts are compared: in lower case, without its port, the brackets of an IPv6 address nor a final dot. Compared as
/// text: no pattern is ever run on it (§11 Données).
/// </summary>
public sealed record FlowHost
{
    private const char Port = ':';

    public FlowHost(string value)
    {
        Value = WithoutPort(value.Trim().ToLowerInvariant()).TrimEnd('.');
    }

    /// <summary>The host as it is compared: <c>orders.recette.example</c>.</summary>
    public string Value { get; }

    /// <summary>What precedes the port; an IPv6 address holds several colons, and has a port only after its brackets.</summary>
    private static string WithoutPort(string host)
    {
        if (host.StartsWith('['))
        {
            return host[1..].Split(']', 2)[0];
        }

        var parts = host.Split(Port);
        return parts.Length == 2 ? parts[0] : host;
    }
}
