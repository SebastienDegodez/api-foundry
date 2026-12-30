using System.Globalization;

namespace Foundry.Domain.Design;

/// <summary>
/// The host of a flow, observed (<c>server.address</c>) or declared by the label <c>foundry-service-host</c> (E2.4), as
/// two hosts are compared: in lower case, without its port, the brackets of an IPv6 address nor a final dot. Compared as
/// text: no pattern is ever run on it (§11 Données).
/// </summary>
public sealed record FlowHost
{
    private const char Port = ':';
    private const char Path = '/';

    public FlowHost(string value)
    {
        Value = WithoutPort(value.Trim().ToLowerInvariant()).TrimEnd('.');
    }

    /// <summary>The host that text names, none for a blank text, nor for a URL or a path, which hold a <c>/</c>.</summary>
    public static FlowHost? Read(string? value) =>
        string.IsNullOrWhiteSpace(value) || value.Contains(Path) ? null : new FlowHost(value);

    /// <summary>The host as it is compared: <c>orders.recette.example</c>.</summary>
    public string Value { get; }

    /// <summary>
    /// What precedes the port, a number after the only colon; an IPv6 address holds several colons, and has a port only
    /// after its brackets.
    /// </summary>
    private static string WithoutPort(string host)
    {
        if (host.StartsWith('['))
        {
            return host[1..].Split(']', 2)[0];
        }

        var parts = host.Split(Port);
        return parts.Length == 2 && ushort.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out _) ? parts[0] : host;
    }
}
