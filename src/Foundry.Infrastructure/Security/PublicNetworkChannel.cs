using System.Net;
using System.Net.Sockets;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The HTTP channel towards an address someone else chose, the provider of a partner company (FR-603), or that nobody types, the issuer of
/// the pipelines of an organisation of Azure DevOps (EP-007): it only reaches public
/// addresses, by <c>https</c>, and follows no redirection, so that neither the issuer declared nor the endpoints its
/// discovery names ever reach the network of Foundry (server-side request forgery). The name is resolved here and the
/// connection opened to the very address checked, so that a name that changes its address in between gains nothing. Behind an
/// outgoing proxy, the proxy resolves the name and decides; an address written as such is still checked.
/// </summary>
internal static class PublicNetworkChannel
{
    /// <summary>The networks no public host is on (IANA special-purpose registries), IPv4 then IPv6.</summary>
    private static readonly IPNetwork[] Private =
    [
        .. new[]
        {
            "0.0.0.0/8", "10.0.0.0/8", "100.64.0.0/10", "127.0.0.0/8", "169.254.0.0/16", "172.16.0.0/12", "192.0.0.0/24", "192.0.2.0/24",
            "192.88.99.0/24", "192.168.0.0/16", "198.18.0.0/15", "198.51.100.0/24", "203.0.113.0/24", "224.0.0.0/4", "240.0.0.0/4",
        }.Select(network => IPNetwork.Parse(network)),
    ];

    /// <summary>The IPv6 addresses that are public: the global unicast ones, but those that carry an IPv4 address or a documentation one.</summary>
    private static readonly IPNetwork GlobalUnicast = IPNetwork.Parse("2000::/3");

    private static readonly IPNetwork[] NotPublic = [IPNetwork.Parse("2001::/23"), IPNetwork.Parse("2001:db8::/32"), IPNetwork.Parse("2002::/16"), IPNetwork.Parse("3fff::/20")];

    public static HttpMessageHandler Create(bool useProxy = true) => new SecureOnly
    {
        InnerHandler = new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = useProxy, ConnectCallback = ConnectAsync },
    };

    /// <summary>Whether this address is one of the public network.</summary>
    internal static bool IsPublic(IPAddress address)
    {
        var plain = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        return plain.AddressFamily == AddressFamily.InterNetwork
            ? !Array.Exists(Private, network => network.Contains(plain))
            : GlobalUnicast.Contains(plain) && !Array.Exists(NotPublic, network => network.Contains(plain));
    }

    /// <summary>Whether this channel would ask for this address: by <c>https</c>, and not one written as a private address. A name is only resolved when it is asked.</summary>
    internal static bool MayAsk(Uri address) => address.Scheme == Uri.UriSchemeHttps && !NamesPrivate(address);

    private static bool NamesPrivate(Uri address) => IPAddress.TryParse(address.IdnHost.Trim('[', ']'), out var literal) && !IsPublic(literal);

    private static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var target = context.DnsEndPoint;
        var addresses = await Dns.GetHostAddressesAsync(target.Host, cancellationToken).ConfigureAwait(false);
        var proxied = context.InitialRequestMessage.RequestUri is { } asked && !string.Equals(asked.IdnHost, target.Host.Trim('[', ']'), StringComparison.OrdinalIgnoreCase);
        var reachable = proxied ? addresses : Array.FindAll(addresses, IsPublic);
        if (reachable.Length == 0)
        {
            throw Refused(target.Host);
        }

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(reachable, target.Port, cancellationToken).ConfigureAwait(false);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    private static HttpRequestException Refused(string host) => new($"{host} is no address of the public network: this provider is only reached there");

    /// <summary>Refuses a request that is not <c>https</c>, or that names a private address, before any connection, a proxy's included.</summary>
    private sealed class SecureOnly : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var address = request.RequestUri!;
            if (address.Scheme != Uri.UriSchemeHttps)
            {
                throw new HttpRequestException($"{address.Host} is not reached by https: this provider is only reached so");
            }

            return NamesPrivate(address)
                ? throw Refused(address.Host)
                : base.SendAsync(request, cancellationToken);
        }
    }
}
