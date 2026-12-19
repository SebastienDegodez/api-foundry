using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Foundry.UnitTest.TrafficDeduplication;
using Foundry.UnitTest.TrafficReception;

namespace Foundry.UnitTest.VersionReplay;

/// <summary>
/// Test design's sampler of the traffic of a replay (FR-302, E2.15, NFR-02) beyond the scenarios of the story: the traffic
/// samples of acme-payments v2.4.1 (<see cref="AcmeRefundsContract"/>) that payments-team received, with the seed 42. A sample
/// writes its parameters, its bodies and its response as received, the algorithm that produced it; no sample when nothing
/// was received; a sample that still shows a value its sender masked, in a parameter or a body, is left out.
/// </summary>
public sealed class TrafficSamplesOfDesignTests
{
    private const string Api = "acme-payments";
    private const string Capture = "POST /payments/{paymentId}/capture";
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly ApiIdentity InForce = ApiIdentity.Of(Api, "2.4.1");

    private readonly InMemoryObservedCalls traffic = new();
    private readonly InMemoryContracts contracts = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryTeamFolder teamFolder = new();

    public TrafficSamplesOfDesignTests()
    {
        var document = new ContractDocument("acme-payments-2.4.1.yaml", "contrat acme-payments 2.4.1 de Microcks");
        contracts.ImportApi(InForce, document);
        contractReader.Prepare(document.Name, AcmeRefundsContract.Contract());
        teamFolder.Configure(PaymentsTeam, "42");
    }

    [Fact]
    public async Task Nothing_received_samples_nothing()
    {
        Assert.Empty(await SampledAsync());
    }

    [Fact]
    public async Task A_sample_writes_its_parameters_its_bodies_and_its_response_as_received_and_its_algorithm()
    {
        traffic.Receive(PaymentsTeam, 3, Api, "POST /payments/pay_42/capture", (200, string.Empty, """{"status":"CAPTURED"}"""));

        var sample = Assert.Single(await SampledAsync());

        Assert.Equal((Capture, "traffic-1", 3L, "traffic.dedup v1"), (sample.Operation, sample.Name, sample.Calls, sample.Algorithm));
        Assert.Equal([KeyValuePair.Create("paymentId", "pay_42")], sample.Request.Parameters);
        Assert.Equal(string.Empty, sample.Request.Body);
        Assert.Equal(new PublishedSampleResponse("200", "application/json", """{"status":"CAPTURED"}"""), sample.Response);
    }

    [Fact]
    public async Task A_response_without_body_is_written_without_media_type_nor_body()
    {
        traffic.Receive(PaymentsTeam, 1, Api, "POST /payments/pay_42/capture", (200, string.Empty, string.Empty));

        var sample = Assert.Single(await SampledAsync());

        Assert.Equal(new PublishedSampleResponse("200", string.Empty, string.Empty), sample.Response);
    }

    [Fact]
    public async Task A_sample_whose_parameter_its_sender_masked_is_left_out()
    {
        traffic.Receive(PaymentsTeam, 2, Api, "POST /payments/****/capture", (200, string.Empty, """{"status":"CAPTURED"}"""));

        Assert.Empty(await SampledAsync());
    }

    [Fact]
    public async Task A_sample_whose_response_holds_a_value_its_sender_masked_is_left_out()
    {
        traffic.Receive(PaymentsTeam, 2, Api, "POST /payments/pay_42/capture", (200, string.Empty, """{"status":"****"}"""));

        Assert.Empty(await SampledAsync());
    }

    [Fact]
    public async Task A_sample_whose_request_holds_a_value_its_sender_masked_in_a_field_the_contract_does_not_declare_is_left_out()
    {
        traffic.Receive(PaymentsTeam, 2, Api, "POST /refunds", (201, """{"amount":2500,"reason":"duplicate","note":"****"}""", """{"id":"rf_1","status":"PENDING"}"""));

        Assert.Empty(await SampledAsync());
    }

    private async Task<IReadOnlyList<PublishedTrafficSample>> SampledAsync() =>
        await new TrafficSamplesOfDesign(
                TrafficProposalWiring.Sources(contracts, contractReader, traffic),
                new ObservedTrafficExchanges(new Foundry.Application.Traffic.TrafficObservations(traffic, traffic, traffic)),
                new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())),
                new SeededDrawSource())
            .SampledSinceAsync(PaymentsTeam, InForce, traffic.GetUtcNow().AddDays(-1), TestContext.Current.CancellationToken);
}
