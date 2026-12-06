using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.HarImport;

/// <summary>
/// The bounds of the HAR import (E2.17, §11 Innocuité), sized for the chart's 512 MiB pod, as Java's <c>foundry.har.*</c>:
/// the largest file it reads (<c>max-file-size</c>, 8 MiB, under the 10 MiB a request may carry), how far a gzip file may
/// inflate (<c>max-inflated-size</c>, 32 MiB, and no more than <c>max-inflation-ratio</c> times its size, at least 1 MiB),
/// how many entries it reads (<c>max-entries</c>), how long one body may be (<c>max-body-characters</c>), and how many
/// imports run at once on a replica (<c>concurrent-imports</c>).
/// </summary>
public sealed record HarLimits(int MaxFileSize, int MaxInflatedSize, int MaxInflationRatio, int MaxEntries, int MaxBodyCharacters, int ConcurrentImports)
{
    private const string Prefix = "foundry.har.";

    public static HarLimits Standard { get; } = new(8_388_608, 33_554_432, 32, 2000, 262_144, 2);

    public static HarLimits From(IConfiguration configuration)
    {
        var standard = Standard;
        return new HarLimits(
            FoundrySettings.Number(configuration, Prefix + "max-file-size", standard.MaxFileSize),
            FoundrySettings.Number(configuration, Prefix + "max-inflated-size", standard.MaxInflatedSize),
            FoundrySettings.Number(configuration, Prefix + "max-inflation-ratio", standard.MaxInflationRatio),
            FoundrySettings.Number(configuration, Prefix + "max-entries", standard.MaxEntries),
            FoundrySettings.Number(configuration, Prefix + "max-body-characters", standard.MaxBodyCharacters),
            FoundrySettings.Number(configuration, Prefix + "concurrent-imports", standard.ConcurrentImports));
    }

    /// <summary>How far a gzip file of this many bytes may inflate: its ratio, at least 1 MiB, at most the inflated bound.</summary>
    public long InflationLimit(int length) => Math.Min(MaxInflatedSize, Math.Max(1 << 20, (long)length * MaxInflationRatio));
}
