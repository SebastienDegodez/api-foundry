using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Foundry.Api.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Foundry.Api.Security;

/// <summary>
/// How often one client may ask the addresses open to anyone that name a partner company (NFR-07): that of a portal
/// (<c>/api/partner/portals/{company}</c>) and those of its sign-in (<c>/bff/partners/{company}/…</c>), so that the companies are
/// not guessed name after name. The way back from the provider (<c>callback</c>, <c>signed-out</c>) has a measure of its own, so
/// that guesses never keep out the people who are signing in. The rest of what <c>/api</c> answers without sign-in is measured too, far
/// higher: the front of API Foundry MCP asks it for every agent. Past it, <c>TooManyRequests</c> (429) says when to ask again; every
/// other route is unlimited. The client is the address of the connection, as the host knows it: never what a header says, unless
/// the platform declares its proxy to ASP.NET Core (<c>ASPNETCORE_FORWARDEDHEADERS_ENABLED</c>), which then reads the last
/// address of <c>X-Forwarded-For</c> alone (its <c>ForwardLimit</c> is 1), the one that proxy wrote. Behind a proxy that is not
/// declared, every client is the proxy, and they share the measure.
/// </summary>
internal static class PortalAddressLimit
{
    private const int Requests = 120;
    private const int OpenRequests = 60_000;
    private const string Portals = "/api/partner/portals";
    private const string Presence = "/api/agent-presence";
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddPortalAddressLimit(this IServiceCollection services) => services.AddRateLimiter(options =>
    {
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context => MeasureOf(context.Request.Path) is { } measure
            ? AtMost(Requests, measure, context)
            : IsOpen(context) && OpenMeasureOf(context.Request) is { } open ? AtMost(OpenRequests, open, context) : RateLimitPartition.GetNoLimiter(string.Empty));
        options.OnRejected = async (rejected, cancellationToken) =>
        {
            var wait = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var left) ? left : Window;
            var json = rejected.HttpContext.RequestServices.GetRequiredService<IOptions<JsonOptions>>();
            await new RefusalHandler(json).TryHandleAsync(rejected.HttpContext, new TooManyRequestsException((int)Math.Ceiling(wait.TotalSeconds)), cancellationToken);
        };
    });

    /// <summary>So many requests in a minute, for the client of this one.</summary>
    private static RateLimitPartition<string> AtMost(int requests, string measure, HttpContext context) =>
        RateLimitPartition.GetFixedWindowLimiter(measure + " " + ClientOf(context.Connection.RemoteIpAddress), _ => new FixedWindowRateLimiterOptions { PermitLimit = requests, Window = Window });

    /// <summary>
    /// What a route open to anyone is measured with: the client; and for the front of API Foundry MCP, which asks for every agent from one address,
    /// one of 256 measures by the token of the agent, so that whoever makes up tokens fills no memory. An agent without token is not measured:
    /// nothing is read for it.
    /// </summary>
    private static string? OpenMeasureOf(HttpRequest request) => !request.Path.StartsWithSegments(Presence) ? "open"
        : request.Headers.Authorization.ToString() is { Length: > 0 } token ? "agent " + SHA256.HashData(Encoding.UTF8.GetBytes(token))[0]
        : null;

    /// <summary>Whether anyone may ask it of the API: neither the page nor the probes of the platform.</summary>
    private static bool IsOpen(HttpContext context) =>
        context.Request.Path.StartsWithSegments("/api") && context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null;

    /// <summary>What an address is measured with: the way back from a provider, or the other ones that name a company; nothing for any other address.</summary>
    private static string? MeasureOf(PathString path)
    {
        if (PartnerSession.CompanyOf(path) is not null)
        {
            return PartnerSession.IsWayBack(path) ? "back" : "name";
        }

        return path.StartsWithSegments(Portals, StringComparison.OrdinalIgnoreCase) ? "name" : null;
    }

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
