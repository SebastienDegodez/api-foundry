using Foundry.Api.Traffic;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// The Api host every OTLP receiver test shares, as the Java <c>@QuarkusTest</c>s share one application: the test settings
/// of <c>application.properties</c> (read timeout 2 s, 24 connections, the test token file), and the traffic settings of
/// the Java test team folders the receiver tests read (<see cref="TestTeamFolders"/>).
/// </summary>
public sealed class OtlpHost : FoundryHost
{
    internal OtlpReceiver Receiver => Services.GetRequiredService<OtlpReceiver>();

    internal T Service<T>()
        where T : notnull => Services.GetRequiredService<T>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("foundry:otlp:http:read-timeout-seconds", "2");
        builder.UseSetting("foundry:otlp:http:max-connections", "24");
        builder.UseSetting("foundry:otlp:http:max-connections-per-address", "24");
        builder.UseSetting("foundry:traffic:tokens-path", Path.Combine(AppContext.BaseDirectory, "Simulations", "traffic", "tokens.properties"));
        builder.ConfigureTestServices(services => services.AddSingleton<ITeamTrafficSettingsGateway, TestTeamFolders>());
    }

    /// <summary>
    /// What the Java test team folders (<c>foundry-app/src/test/resources/team-spaces</c>) set for the traffic the receiver
    /// tests send: payments-team reads its response bodies also from <c>response_body</c> and keeps 7 days, paused-team
    /// switched its reception off, every other team space the standard settings. The adapter that reads those folders
    /// (Java's <c>FileSystemTeamFolder</c>) comes with the team context (M4).
    /// </summary>
    private sealed class TestTeamFolders : ITeamTrafficSettingsGateway
    {
        public TrafficSettings SettingsOf(TeamSpaceId teamSpaceId) => teamSpaceId.Value == "payments-team"
            ? new TrafficSettings(BodyAttributes.WithAliases([], ["response_body"]), RetentionPeriod.OfDays(7))
            : TrafficSettings.Standard();

        public ReceptionSwitch ReceptionOf(TeamSpaceId teamSpaceId) =>
            teamSpaceId.Value == "paused-team" ? ReceptionSwitch.Off : ReceptionSwitch.On;
    }
}

/// <summary>The receiver tests share one host and run one after the other, as the Java ones do.</summary>
[CollectionDefinition(Name)]
public sealed class OtlpReceiverTests : ICollectionFixture<OtlpHost>
{
    public const string Name = "otlp-receiver";
}
