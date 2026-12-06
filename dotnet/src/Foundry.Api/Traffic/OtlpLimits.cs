using Foundry.Infrastructure.Settings;

namespace Foundry.Api.Traffic;

/// <summary>
/// The bounds of the OTLP receiver (E2.1, §11 Innocuité), sized for the chart's 512 MiB pod: its port and host; the
/// largest request it reads (<c>max-request-size</c>, a declared <c>Content-Length</c>) and how far one gzip request may
/// inflate (<c>max-decompressed-size</c>, and no more than <c>max-inflation-ratio</c> times its size, at least 1 MiB); how
/// many exports it reads at once and the bytes they may hold together (<c>in-flight-budget</c>, request and inflated bytes
/// reserved before a byte is read), one team space holding at most half of each; how long a request's headers, then its
/// body, may take to arrive (<c>read-timeout-seconds</c>); how many connections it keeps open, and from one remote
/// address (<c>max-connections-per-address</c>). Settings <c>foundry.otlp.http.*</c>, the Java defaults; the gRPC port is
/// <c>foundry.otlp.grpc.port</c> (4317).
/// </summary>
internal sealed record OtlpLimits(
    int Port,
    string Host,
    int MaxRequestSize,
    int MaxDecompressedSize,
    int MaxInflationRatio,
    int ConcurrentExports,
    long InFlightBudget,
    int ReadTimeoutSeconds,
    int MaxConnections,
    int MaxConnectionsPerAddress,
    int GrpcPort)
{
    private const string Prefix = "foundry.otlp.http.";

    public static OtlpLimits Standard { get; } = new(4318, "0.0.0.0", 4_194_304, 8_388_608, 32, 8, 16_777_216, 10, 1024, 32, 4317);

    public TimeSpan ReadTimeout => TimeSpan.FromSeconds(ReadTimeoutSeconds);

    public static OtlpLimits From(IConfiguration configuration)
    {
        var standard = Standard;
        return new OtlpLimits(
            FoundrySettings.Number(configuration, Prefix + "port", standard.Port),
            FoundrySettings.Text(configuration, Prefix + "host") ?? standard.Host,
            FoundrySettings.Number(configuration, Prefix + "max-request-size", standard.MaxRequestSize),
            FoundrySettings.Number(configuration, Prefix + "max-decompressed-size", standard.MaxDecompressedSize),
            FoundrySettings.Number(configuration, Prefix + "max-inflation-ratio", standard.MaxInflationRatio),
            FoundrySettings.Number(configuration, Prefix + "concurrent-exports", standard.ConcurrentExports),
            FoundrySettings.LargeNumber(configuration, Prefix + "in-flight-budget", standard.InFlightBudget),
            FoundrySettings.Number(configuration, Prefix + "read-timeout-seconds", standard.ReadTimeoutSeconds),
            FoundrySettings.Number(configuration, Prefix + "max-connections", standard.MaxConnections),
            FoundrySettings.Number(configuration, Prefix + "max-connections-per-address", standard.MaxConnectionsPerAddress),
            FoundrySettings.Number(configuration, "foundry.otlp.grpc.port", standard.GrpcPort));
    }
}
