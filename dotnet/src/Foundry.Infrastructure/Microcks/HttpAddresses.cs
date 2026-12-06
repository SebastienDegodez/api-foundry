namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// An address option (<c>--microcks-url</c>) checked as the Java command line checks it, with the rules of Java's
/// <c>URI</c>: an absolute <c>http</c> or <c>https</c> address (lower case, as Java compares) with a host.
/// </summary>
public static class HttpAddresses
{
    /// <summary>The scheme and host of an address, as written, or none when it is not an absolute http or https address with a host (Java's <c>URI.getScheme()</c> and <c>getHost()</c>).</summary>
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
