using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using static Foundry.Application.Design.TrafficCountsViewModel;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>
/// The story's setting for the tests of the counting passes and of the reading, outside the scenarios: payments-team, which
/// keeps its traffic 7 days, owns each version of acme-payments it imports from acme/payments-contracts, the flow
/// refunds-svc bound to acme-payments 2.3.0; Foundry counts from 2026-12-02 at 09:58.
/// </summary>
internal static class PaymentsCounting
{
    public static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    public static readonly OperationKey Refunds = new("POST /refunds");
    public static readonly DateTimeOffset Started = new(2026, 12, 2, 9, 58, 0, TimeSpan.Zero);
    private static readonly OperationKey Capture = new("POST /payments/{paymentId}/capture");
    private static readonly RepositoryName Repository = new(Forge.GitHub, "acme/payments-contracts");
    private const string Service = "refunds-svc";

    /// <summary>Foundry with these versions of acme-payments imported (2.3.0 alone by default), not started yet.</summary>
    public static CountingFoundry Counting(params ApiIdentity[] versions) => Counting(DeclaredHeaders.None(), versions);

    /// <summary>The same, the response of refunds.create declaring these headers.</summary>
    public static CountingFoundry Counting(DeclaredHeaders headers, params ApiIdentity[] versions)
    {
        var foundry = new CountingFoundry();
        foreach (var version in versions.DefaultIfEmpty(AcmePayments.Identity))
        {
            foundry.ImportApi(
                version,
                AcmePayments.Contract(version, Refunds, 100000m, "201", Capture, "200", headers),
                PaymentsTeam,
                Repository,
                new RepositoryScope(Forge.GitHub, "acme/*"));
        }

        foundry.BindFlow(AcmePayments.Identity, Service);
        foundry.Settings.Keep(PaymentsTeam, 7);
        return foundry;
    }

    /// <summary>payments-ledger 1.0, which only the repository of payments-team describes: its flow is bound by its name.</summary>
    public static readonly ApiIdentity Ledger = ApiIdentity.Of("payments-ledger", "1.0");

    /// <summary>Commits payments-ledger to the repository of payments-team.</summary>
    public static void CommitLedger(this CountingFoundry foundry)
    {
        foundry.CommitApi(
            AcmePayments.Contract(Ledger, Refunds, 100000m, "201", Capture, "200"), PaymentsTeam, Repository, new RepositoryScope(Forge.GitHub, "acme/*"), "ledger.yaml");
    }

    /// <summary>payments-ledger leaves the repository of payments-team.</summary>
    public static void DeleteLedger(this CountingFoundry foundry) => foundry.DeleteApi(Repository, "ledger.yaml");

    /// <summary>The service named as payments-ledger receives that many refunds of that body at that moment.</summary>
    public static Task ReceiveLedgerRefunds(this CountingFoundry foundry, DateTimeOffset at, int calls, string body) =>
        foundry.Receive(at, PaymentsTeam, Ledger.Name.Value, Enumerable.Repeat(new ReplicaTraffic.ServerCall("POST", "/refunds", 201, body, string.Empty), calls));

    /// <summary>refunds-svc receives that many refunds of that body at that moment.</summary>
    public static Task ReceiveRefunds(this CountingFoundry foundry, DateTimeOffset at, int calls, string body) =>
        foundry.Receive(at, PaymentsTeam, Service, Enumerable.Repeat(new ReplicaTraffic.ServerCall("POST", "/refunds", 201, body, string.Empty), calls));

    /// <summary>refunds-svc receives that many refunds of that body at that moment, each answered with these response headers.</summary>
    public static Task ReceiveRefunds(this CountingFoundry foundry, DateTimeOffset at, int calls, string body, IReadOnlyList<string> headers) =>
        foundry.Receive(at, PaymentsTeam, Service, Enumerable.Repeat(new ReplicaTraffic.ServerCall("POST", "/refunds", 201, body, string.Empty, headers), calls));

    /// <summary>What the team space shows of refunds.create of that version of acme-payments.</summary>
    public static async Task<OperationCountsView> RefundsShown(this CountingFoundry foundry, ApiIdentity? version = null)
    {
        var api = version ?? AcmePayments.Identity;
        return (await foundry.Read(PaymentsTeam)).Apis
            .Single(shown => shown.ApiName == api.Name.Value && shown.ApiVersion == api.Version.Value)
            .Operations.Single(operation => operation.Operation == Refunds.Value);
    }
}
