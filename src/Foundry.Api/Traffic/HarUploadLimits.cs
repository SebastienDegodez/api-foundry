using Foundry.Toolkit.Settings;

namespace Foundry.Api.Traffic;

/// <summary>
/// The bounds of the file a HAR import receives (E2.17, §11 Innocuité), sized for the chart's 512 MiB pod, settings
/// <c>foundry.har.*</c>: the largest file it reads (<c>max-file-size</c>, 8 MiB, under the 10 MiB a request may carry), how
/// far a gzip file may inflate (<c>max-inflated-size</c>, 32 MiB, and no more than <c>max-inflation-ratio</c> times its size,
/// at least 1 MiB), and how many imports run at once on a replica (<c>concurrent-imports</c>). The adapter that reads the
/// file bounds its entries and their bodies.
/// </summary>
internal sealed record HarUploadLimits(int MaxFileSize, int MaxInflatedSize, int MaxInflationRatio, int ConcurrentImports)
{
    private const string Prefix = "foundry.har.";

    public static HarUploadLimits Standard { get; } = new(8_388_608, 33_554_432, 32, 2);

    public static HarUploadLimits From(IConfiguration configuration) => new(
        FoundrySettings.Number(configuration, Prefix + "max-file-size", Standard.MaxFileSize),
        FoundrySettings.Number(configuration, Prefix + "max-inflated-size", Standard.MaxInflatedSize),
        FoundrySettings.Number(configuration, Prefix + "max-inflation-ratio", Standard.MaxInflationRatio),
        FoundrySettings.Number(configuration, Prefix + "concurrent-imports", Standard.ConcurrentImports));

    /// <summary>How far a gzip file of this many bytes may inflate: its ratio, at least 1 MiB, at most the inflated bound.</summary>
    public long InflationLimit(int length) => Math.Min(MaxInflatedSize, Math.Max(1 << 20, (long)length * MaxInflationRatio));
}
