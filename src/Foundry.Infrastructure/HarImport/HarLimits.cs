using Foundry.Toolkit.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.HarImport;

/// <summary>
/// The bounds of what is read inside a HAR file (E2.17, §11 Innocuité), settings <c>foundry.har.*</c>: how many entries
/// (<c>max-entries</c>) and how long one body may be (<c>max-body-characters</c>). The entry point bounds the file itself.
/// </summary>
internal sealed record HarLimits(int MaxEntries, int MaxBodyCharacters)
{
    private const string Prefix = "foundry.har.";

    public static HarLimits Standard { get; } = new(2000, 262_144);

    public static HarLimits From(IConfiguration configuration) => new(
        FoundrySettings.Number(configuration, Prefix + "max-entries", Standard.MaxEntries),
        FoundrySettings.Number(configuration, Prefix + "max-body-characters", Standard.MaxBodyCharacters));
}
