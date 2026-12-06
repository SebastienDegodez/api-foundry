using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DeliveryPreview;
using static Foundry.Application.Shared.Design.ConsolidatedContractViewModel;

namespace Foundry.UnitTest.ContractFromTraffic;

/// <summary>
/// The download of an OpenAPI consolidated from traffic that contract-from-traffic.feature leaves open (E2.4, E1.10): the
/// checks of E1.10 read the whole document before it leaves, the file is named from the flow key with every character other
/// than a lower-case ASCII letter, a digit or <c>-</c> written <c>-</c>, and the pull request text the checks read names it.
/// </summary>
public sealed class TrafficContractDownloadTests
{
    private const string Digest = "previewed";
    private const string Document = "openapi: 3.0.3\npaths:\n  /orders:\n    post: {}\n";

    private static readonly TeamSpaceId OrdersTeam = new("orders-team");

    private readonly KeptPreviews previews = new();
    private readonly RecordedChecks checks = new();

    [Fact]
    public void ASecretInTheDocumentBlocksTheDownload()
    {
        previews.Keep(OrdersTeam, Digest, Consolidated("orders-svc", Document + "# aws: AKIAIOSFODNN7EXAMPLE\n"));

        var blocked = Assert.Throws<DeliveryBlockedException>(Download);

        Assert.Equal([DeliveryCheck.NoSecret], blocked.Failed().Select(result => result.Check));
        Assert.Single(checks.Read);
    }

    [Fact]
    public void ADocumentTheChecksPassLeavesUnderTheNameOfItsFlowAndThePullRequestTextNamesIt()
    {
        previews.Keep(OrdersTeam, Digest, Consolidated("orders-svc", Document));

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
        previews.Keep(OrdersTeam, Digest, Consolidated(flow, Document));

        Assert.Equal(name, Download().Name);
    }

    private TrafficContractFile Download() =>
        new DownloadTrafficContractUseCase(previews, checks).Download(new DownloadTrafficContractQuery(OrdersTeam, "orders-svc", Digest));

    private static ConsolidatedContractViewModel Consolidated(string flow, string document) =>
        new(flow, [], [new OperationView("POST", "/orders", 1, [])], [], 0, [], document);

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
