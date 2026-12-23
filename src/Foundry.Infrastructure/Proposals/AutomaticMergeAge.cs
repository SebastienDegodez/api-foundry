using Foundry.Application.Shared;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// How long the instance lets an automatic merge await its forge before it gives it up (E4.3):
/// <c>foundry.automatic-merge.max-age</c> (<c>FOUNDRY_AUTOMATIC_MERGE_MAX_AGE</c>), a Foundry duration, seven days by default.
/// </summary>
internal static class AutomaticMergeAge
{
    internal const string Setting = "foundry.automatic-merge.max-age";

    private const string Standard = "7d";

    /// <summary>The age set, above zero, else the start is refused: zero would give up every merge the forge is not ready for.</summary>
    internal static TimeSpan Of(IConfiguration configuration)
    {
        var text = FoundrySettings.Text(configuration, Setting) is { Length: > 0 } value ? value : Standard;
        var age = Read(text);
        return age > TimeSpan.Zero ? age : throw Refused(text);
    }

    private static TimeSpan Read(string text)
    {
        try
        {
            return FoundryDurations.Parse(text);
        }
        catch (Exception unreadable) when (unreadable is FormatException or OverflowException or ArgumentException)
        {
            throw Refused(text, unreadable);
        }
    }

    // Stryker disable once String : the message of a start refused on its setting, kept for the operator who reads the log, never sent to a client
    private static InvalidOperationException Refused(string text, Exception? unreadable = null) =>
        new($"{Setting} must be a duration above zero, not '{Printable.Of(text)}' (7d, 12h, PT168H)", unreadable);
}
