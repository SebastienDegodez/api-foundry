using Microsoft.Extensions.Caching.Distributed;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// When a session of the browser ends, read from the options the cookie handler gives: an absolute end, the instant its
/// ticket expires. A sliding end is the cookie handler's own (it keeps the session again at each renewal), never the store's.
/// </summary>
internal static class BrowserSessionEnd
{
    /// <exception cref="ArgumentException">The options give no absolute end.</exception>
    public static DateTimeOffset Of(DistributedCacheEntryOptions options, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.AbsoluteExpiration is { } end)
        {
            return end;
        }

        if (options.AbsoluteExpirationRelativeToNow is { } after)
        {
            return clock.GetUtcNow() + after;
        }

        // Stryker disable once String : exception message; the test reads the type of the refusal
        throw new ArgumentException("A session of the browser is kept until an absolute end", nameof(options));
    }
}
