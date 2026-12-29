using System.Globalization;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;

namespace Foundry.Api.Security;

/// <summary>
/// How often one person, one of their agents, or one application, may change something through the HTTP API: <see cref="Writes"/> times in a minute of the clock on
/// each replica, as a personal token, which has a measure of its own (<see cref="TokenCallIntake"/>). An agent in a loop is then told to slow
/// down before it weighs on the others. Every call the caller may make counts, but <c>GET</c>; every call of an agent counts (NFR-A04), those that
/// only read, those outside <c>/api</c> and those refused to agents included. The answer says what is left (<c>RateLimit</c>, with <c>RateLimit-Policy</c>). Past the limit, <c>TooManyRequests</c> (429) says when to ask again (<c>Retry-After</c>).
/// </summary>
internal sealed class WriteLimit(TimeProvider clock)
{
    public const int Writes = 600;

    private const string Policy = "\"writes\"";
    private static readonly string Told = string.Create(CultureInfo.InvariantCulture, $"{Policy};q={Writes};w=60");

    private readonly Lock counting = new();
    private ClockMinute minute = ClockMinute.At(DateTimeOffset.MinValue);
    private Dictionary<(PersonId Person, AgentReference? Agent), int> made = [];

    /// <summary>Once the caller is known, before what an agent may do is asked and before the route runs.</summary>
    public static Task PassAsync(HttpContext context, RequestDelegate next)
    {
        if (IsCounted(context))
        {
            context.RequestServices.GetRequiredService<WriteLimit>().Count(context);
        }

        return next(context);
    }

    private static bool IsCounted(HttpContext context) => McpAgents.NamedIn(context) is not null || IsAChange(context);

    private static bool IsAChange(HttpContext context) =>
        context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
        && !HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method) && !HttpMethods.IsOptions(context.Request.Method)
        && context.GetEndpoint() is { } endpoint && endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null
        && context.User.Identity?.AuthenticationType != UserAuthorizationModule.PersonalTokens;

    private void Count(HttpContext context)
    {
        var now = clock.GetUtcNow();
        var (left, wait) = LeftTo((CallerIdentity.Of(context), McpAgents.NamedIn(context)), now);
        // When the answer starts: a refusal clears what was written before it.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["RateLimit-Policy"] = Told;
            context.Response.Headers["RateLimit"] = string.Create(CultureInfo.InvariantCulture, $"{Policy};a={Math.Max(left, 0)};w={wait}");
            return Task.CompletedTask;
        });
        if (left < 0)
        {
            throw new TooManyRequestsException(wait);
        }
    }

    /// <summary>The calls left to this caller once this one is made, less than none when the minute is full, and the seconds before the next minute.</summary>
    private (int Left, int Wait) LeftTo((PersonId Person, AgentReference? Agent) caller, DateTimeOffset now)
    {
        lock (counting)
        {
            var current = ClockMinute.At(now);
            if (current.Follows(minute))
            {
                made = [];
            }

            minute = minute.OnceTheClockSays(current);
            var one = Math.Min(made.GetValueOrDefault(caller) + 1, Writes + 1);
            made[caller] = one;
            return (Writes - one, minute.SecondsLeftAt(now));
        }
    }
}
