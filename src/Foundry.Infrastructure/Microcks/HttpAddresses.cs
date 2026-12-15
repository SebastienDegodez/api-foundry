namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// An address option (<c>--microcks-url</c>) checked by the rules of RFC 2396: an absolute <c>http</c> or
/// <c>https</c> address (compared in lower case) with a host.
/// </summary>
internal static class HttpAddresses
{
    /// <summary>The scheme and host of an address, as written, or none when it is not an absolute http or https address with a host.</summary>
    public static (string Scheme, string Host)? Parts(string value)
    {
        try
        {
            var address = ImporterUrl.Parse(value);
            return address.Scheme is "http" or "https" && address.Host is not null ? (address.Scheme, address.Host) : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>The address, or none when it is not an absolute http or https address with a host.</summary>
    public static Uri? Of(string value)
    {
        try
        {
            var address = ImporterUrl.Parse(value);
            var http = address.Scheme is "http" or "https" && address.Host is not null;
            return http && Uri.TryCreate(value, UriKind.Absolute, out var uri) ? uri : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
