using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Foundry.Api.Shared;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Foundry.Api.Security;

/// <summary>
/// How often one client may ask the addresses open to anyone that name a partner company (NFR-07): that of a portal
/// (<c>/api/partner/portals/{company}</c>) and those of its sign-in (<c>/bff/partners/{company}/…</c>), so that the companies are
/// not guessed name after name. Past it, <c>TooManyRequests</c> (429) says when to ask again; every other route is unlimited.
/// The client is the address of the connection, as the host knows it: never what a header says, unless the platform declares
/// its proxy to ASP.NET Core (<c>ASPNETCORE_FORWARDEDHEADERS_ENABLED</c>). Behind a proxy that is not declared, every client is
/// the proxy, and they share the measure.
/// </summary>
internal static class PortalAddressLimit
{
    private const int Requests = 120;
    private const string Portals = "/api/partner/portals";
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddPortalAddressLimit(this IServiceCollection services) => services.AddRateLimiter(options =>
    {
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context => NamesACompany(context.Request.Path)
            ? RateLimitPartition.GetFixedWindowLimiter(ClientOf(context.Connection.RemoteIpAddress), _ => new FixedWindowRateLimiterOptions { PermitLimit = Requests, Window = Window })
            : RateLimitPartition.GetNoLimiter(string.Empty));
        options.OnRejected = async (rejected, cancellationToken) =>
        {
            var wait = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var left) ? left : Window;
            var json = rejected.HttpContext.RequestServices.GetRequiredService<IOptions<JsonOptions>>();
            await new RefusalHandler(json).TryHandleAsync(rejected.HttpContext, new TooManyRequestsException((int)Math.Ceiling(wait.TotalSeconds)), cancellationToken);
        };
    });

    private static bool NamesACompany(PathString path) =>
        path.StartsWithSegments(Portals, StringComparison.OrdinalIgnoreCase) || PartnerSession.CompanyOf(path) is not null;

    /// <summary>The client at this address: an IPv6 one by its network of 64 bits, any address of which one client takes at will.</summary>
    private static string ClientOf(IPAddress? address) => address switch
    {
        null => "unknown",
        { IsIPv4MappedToIPv6: true } => address.MapToIPv4().ToString(),
        { AddressFamily: AddressFamily.InterNetworkV6 } => Convert.ToHexString(address.GetAddressBytes().AsSpan(0, 8)),
        _ => address.ToString(),
    };
}

/// <summary>A client that asks too often: 429 <c>TooManyRequests</c>, retried after <paramref name="retryAfterSeconds"/>.</summary>
internal sealed class TooManyRequestsException(int retryAfterSeconds) : Exception(Reason)
{
    public const string Reason = "TooManyRequests";

    public int RetryAfterSeconds { get; } = retryAfterSeconds;
}
