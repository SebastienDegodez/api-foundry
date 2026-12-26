using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using static Foundry.IntegrationTest.Traffic.OtlpExports;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// The traffic of an archived team space (A2.2): its token is refused over HTTP and gRPC, nothing of it is kept, and that of the other spaces is
/// received as before; restored, it is received again. While nobody can tell which spaces are archived, an export is to be sent again later.
/// </summary>
public sealed class ArchivedSpaceTrafficTest
{
    private static readonly TeamSpaceId Payments = new(ReceivedTraffic.PaymentsTeam);

    [Fact]
    public async Task The_token_of_an_archived_space_is_refused_and_nothing_is_kept_until_it_is_restored()
    {
        await using var host = new OtlpHost();
        var journal = host.Service<ISpaceArchiveJournalGateway>();
        var by = new RoleTrace("Nadia", DateTimeOffset.UnixEpoch);
        await journal.RecordAsync(new RoleDecisionId(Guid.NewGuid()), (held, _) => held.Archive(Payments, new ApisToTransfer([], 0), by), TestContext.Current.CancellationToken);

        var http = await ExportAsync(host, PaymentsToken, Session());
        var grpc = await GrpcExports.ExportAsync(host.Receiver.GrpcPort, PaymentsToken, GrpcExports.Framed(Session()));
        var other = await ExportAsync(host, ClaimsToken, Session());
        var kept = ReceivedTraffic.Exchanges(host);
        await journal.RecordAsync(new RoleDecisionId(Guid.NewGuid()), (held, _) => held.Restore(Payments, by), TestContext.Current.CancellationToken);
        var restored = await ExportAsync(host, PaymentsToken, Session());

        Assert.Equal((401, 16, 200, 200), ((int)http.StatusCode, grpc.GrpcStatus, (int)other.StatusCode, (int)restored.StatusCode));
        Assert.Equal((0, 12), (kept, ReceivedTraffic.Exchanges(host)));
    }

    [Fact]
    public async Task While_nobody_can_tell_which_spaces_are_archived_an_export_is_sent_again_later_and_not_kept()
    {
        await using var host = new UnreadableArchives();

        var answer = await ExportAsync(host, PaymentsToken, Session());

        Assert.Equal((503, 0), ((int)answer.StatusCode, ReceivedTraffic.Exchanges(host)));
    }

    /// <summary>A receiver whose journal of the archived spaces holds a line nobody can read.</summary>
    private sealed class UnreadableArchives : OtlpHost
    {
        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-unreadable-archives-");

        protected override IReadOnlyDictionary<string, string> Settings
        {
            get
            {
                File.WriteAllText(Path.Combine(decisions.CreateSubdirectory(".access").FullName, "space-archives.jsonl"), "{ torn\n");
                return new Dictionary<string, string> { ["foundry.decisions.directory"] = decisions.FullName };
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && decisions.Exists)
            {
                decisions.Delete(recursive: true);
            }
        }
    }
}
