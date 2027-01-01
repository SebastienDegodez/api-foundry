using Foundry.Api.Traffic;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// The Api host every OTLP receiver test shares: the test settings (read timeout 2 s, 24
/// connections from one address, 25 in all, so that the bound per address shows, the test token file, the test team folders <c>tests/Resources/team-spaces</c>, linked: payments-team reads
/// its response bodies also from <c>response_body</c>, paused-team switched its reception off). A host of other bounds
/// derives from it and sets its own after these.
/// </summary>
public class OtlpHost : FoundryHost
{
    internal OtlpReceiver Receiver => Services.GetRequiredService<OtlpReceiver>();

    /// <summary>Karim, of payments-team.</summary>
    protected override string? Groups => "payments-team";

    internal T Service<T>()
        where T : notnull => Services.GetRequiredService<T>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("foundry:otlp:http:read-timeout-seconds", "2");
        builder.UseSetting("foundry:otlp:http:max-connections", "25");
        builder.UseSetting("foundry:otlp:http:max-connections-per-address", "24");
        builder.UseSetting("foundry:traffic:tokens-path", Path.Combine(AppContext.BaseDirectory, "Simulations", "traffic", "tokens.properties"));
        builder.UseSetting("foundry:team-spaces:directory", Path.Combine(AppContext.BaseDirectory, "Simulations", "team-spaces"));
        builder.UseSetting("foundry:github:team-bindings", "values-team=payments/order-api");
    }
}

/// <summary>The receiver tests share one host and run one after the other.</summary>
[CollectionDefinition(Name)]
public sealed class OtlpReceiverTests : ICollectionFixture<OtlpHost>
{
    public const string Name = "otlp-receiver";
}
