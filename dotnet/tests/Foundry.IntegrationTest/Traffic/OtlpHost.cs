using Foundry.Api.Traffic;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// The Api host every OTLP receiver test shares, as the Java <c>@QuarkusTest</c>s share one application: the test settings
/// of <c>application.properties</c> (read timeout 2 s, 24 connections, the test token file, the Java test team folders
/// <c>foundry-app/src/test/resources/team-spaces</c>, linked: payments-team reads its response bodies also from
/// <c>response_body</c>, paused-team switched its reception off).
/// </summary>
public sealed class OtlpHost : FoundryHost
{
    internal OtlpReceiver Receiver => Services.GetRequiredService<OtlpReceiver>();

    /// <summary>Karim, of payments-team, as Java's <c>@TestSecurity(user = "karim", roles = "payments-team")</c>.</summary>
    protected override string? Groups => "payments-team";

    internal T Service<T>()
        where T : notnull => Services.GetRequiredService<T>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("foundry:otlp:http:read-timeout-seconds", "2");
        builder.UseSetting("foundry:otlp:http:max-connections", "24");
        builder.UseSetting("foundry:otlp:http:max-connections-per-address", "24");
        builder.UseSetting("foundry:traffic:tokens-path", Path.Combine(AppContext.BaseDirectory, "Simulations", "traffic", "tokens.properties"));
        builder.UseSetting("foundry:team-spaces:directory", Path.Combine(AppContext.BaseDirectory, "Simulations", "team-spaces"));
    }
}

/// <summary>The receiver tests share one host and run one after the other, as the Java ones do.</summary>
[CollectionDefinition(Name)]
public sealed class OtlpReceiverTests : ICollectionFixture<OtlpHost>
{
    public const string Name = "otlp-receiver";
}
