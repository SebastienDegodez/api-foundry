using Foundry.Application.Shared;
using Foundry.UnitTest.Authorization;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.UnitTest.TrafficReception;

namespace Foundry.UnitTest.HarImport;

/// <summary>
/// An import of a HAR file keeps the team space's log within its retention, as an OTLP export does (H3, §11 Données):
/// har-import.feature has no scenario of it.
/// </summary>
public sealed class HarImportRetentionTests
{
    private const string Host = "api-pastry.preprod.local";
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");

    private readonly InMemoryTraffic traffic = new();
    private readonly InMemoryRecordings recordings = new();
    private readonly ImportHarFileUseCase importHarFile;

    public HarImportRetentionTests()
    {
        importHarFile = new ImportHarFileUseCase(recordings, new PastryHosts(), traffic, traffic, traffic);
    }

    [Fact]
    public async Task AnImportForgetsTheExchangesTheRetentionOfTheTeamSpaceNoLongerKeeps()
    {
        traffic.TravelTo(InMemoryTraffic.Now - TimeSpan.FromDays(8));
        await importHarFile.ImportAsync(PaymentsTeam, recordings.File("monday.har", RecordedSession.Of(Host, 200, "{}", 3).Recording()), TestContext.Current.CancellationToken);
        traffic.TravelTo(InMemoryTraffic.Now);

        await importHarFile.ImportAsync(PaymentsTeam, recordings.File("today.har", RecordedSession.Of(Host, 200, "{}", 2).Recording()), TestContext.Current.CancellationToken);

        Assert.Equal(2, traffic.History(PaymentsTeam).Exchanges().Count);
    }

    private sealed class PastryHosts : IHarImportSources
    {
        public IUserAuthorization User() => SignedInUser.MemberOf(PaymentsTeam.Value);

        public ValueTask<ServedHosts> ServedToAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(ServedHosts.Named([Host]));
    }
}
