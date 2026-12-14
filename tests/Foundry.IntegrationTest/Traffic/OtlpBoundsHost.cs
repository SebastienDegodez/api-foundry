using Microsoft.AspNetCore.Hosting;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// An Api host whose OTLP receiver has bounds of its own, none of them the standard one, so that each setting shows: 1 MiB
/// per request, a gzip request inflated to 4 times its size (at least 1 MiB) and never past 3 MiB, 2 exports read at once,
/// 4 MiB in flight, and a read timeout of 30 s that no test waits for.
/// </summary>
public sealed class OtlpBoundsHost : OtlpHost
{
    public const int OneMiB = 1 << 20;
    public const int MostInflated = 3 * OneMiB;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("foundry:otlp:http:max-request-size", "1048576");
        builder.UseSetting("foundry:otlp:http:max-decompressed-size", "3145728");
        builder.UseSetting("foundry:otlp:http:max-inflation-ratio", "4");
        builder.UseSetting("foundry:otlp:http:concurrent-exports", "2");
        builder.UseSetting("foundry:otlp:http:in-flight-budget", "4194304");
        builder.UseSetting("foundry:otlp:http:read-timeout-seconds", "30");
    }
}
