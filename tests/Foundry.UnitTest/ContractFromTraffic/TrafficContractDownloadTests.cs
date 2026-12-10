using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;
using Foundry.UnitTest.DeliveryPreview;

namespace Foundry.UnitTest.ContractFromTraffic;

/// <summary>
/// The download of an OpenAPI consolidated from traffic that contract-from-traffic.feature leaves open (E2.4, E1.10): the
/// checks of E1.10 read the whole document before it leaves, the file is named from the flow key with every character other
/// than a lower-case ASCII letter, a digit or <c>-</c> written <c>-</c>, and the pull request text the checks read names it.
/// The document downloaded is the one of the contract its preview proposed (FR-107), kept here as it is.
/// </summary>
public sealed class TrafficContractDownloadTests
{
    private const string Digest = "5f3ad1c4a8e0b7d2c6f9e1a4b3d7c0e8f2a5b9c1d4e7f0a3b6c9d2e5f8a1b4c7";
    private const string Document = "openapi: 3.0.3\npaths:\n  /orders:\n    post: {}\n";

    private static readonly TeamSpaceId OrdersTeam = new("orders-team");

    private readonly InMemoryProposedContractStore proposedContracts = new();
    private readonly RecordedChecks checks = new();

    [Fact]
    public void ASecretInTheDocumentBlocksTheDownload()
    {
        Propose("orders-svc", Document + "# aws: AKIAIOSFODNN7EXAMPLE\n");

        var blocked = Assert.Throws<DeliveryBlockedException>(Download);

        Assert.Equal([DeliveryCheck.NoSecret], blocked.Failed().Select(result => result.Check));
        Assert.Single(checks.Read);
    }

    [Fact]
    public void ADocumentTheChecksPassLeavesUnderTheNameOfItsFlowAndThePullRequestTextNamesIt()
    {
        Propose("orders-svc", Document);

        var file = Download();

        Assert.Equal(new TrafficContractFile("orders-svc.openapi.yaml", Document), file);
        var read = Assert.Single(checks.Read);
        Assert.Equal(
            ("orders-svc.openapi.yaml", "OpenAPI consolidated from traffic: orders-svc.openapi.yaml"),
            (read.Content.Description.Title.Value, read.Content.Description.Body.Value));
        Assert.Equal(new SourceContract("orders-svc.openapi.yaml", Document), read.Contract);
    }

    [Theory]
    [InlineData("Orders_v2-é", "-rders-v2--.openapi.yaml")]
    [InlineData("orders-svc.2", "orders-svc-2.openapi.yaml")]
    [InlineData("", "traffic.openapi.yaml")]
    public void TheFileNameKeepsOnlyLowerCaseAsciiLettersDigitsAndDashesOfTheFlow(string flow, string name)
    {
        Propose(flow, Document);

        Assert.Equal(name, Download(flow).Name);
    }

    private TrafficContractFile Download() => Download("orders-svc");

    private TrafficContractFile Download(string flow) =>
        new DownloadTrafficContractUseCase(proposedContracts, checks, new NoConsolidation()).Download(new DownloadTrafficContractQuery(OrdersTeam, flow, Digest));

    /// <summary>The contract a preview of that flow proposed, its document as it is, whatever the checks would have said.</summary>
    private void Propose(string flow, string document) => proposedContracts.Save(ProposedContract.Propose(new ProposedContractId(Digest), OrdersTeam,
        new ProposedContractContent(new ProposedFlow(flow, new ItemName(flow + ".openapi.yaml")),
            new ContractStructure([new ProposedOperation(new OperationRoute("POST", "/orders"), new OperationEvidence(1, []))], new DocumentText(document))),
        DateTimeOffset.UnixEpoch));

    /// <summary>A download of a proposed contract consolidates nothing.</summary>
    private sealed class NoConsolidation : ITrafficContractConsolidation
    {
        public ConsolidatedContractViewModel Consolidate(ConsolidateTrafficContractQuery query) => throw new InvalidOperationException("not asked");
    }

    /// <summary>The checks of the acceptance tests, which keep every candidate they read.</summary>
    private sealed class RecordedChecks : IDeliveryChecks
    {
        private readonly ScriptedDeliveryChecks scripted = new();
        private readonly List<DeliveryCandidate> read = [];

        public IReadOnlyList<DeliveryCandidate> Read => read;

        public CheckReport Check(DeliveryCandidate candidate)
        {
            read.Add(candidate);
            return scripted.Check(candidate);
        }
    }
}
