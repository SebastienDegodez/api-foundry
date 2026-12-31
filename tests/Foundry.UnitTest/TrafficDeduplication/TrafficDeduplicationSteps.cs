using Foundry.UnitTest.Authorization;
// Bindings of traffic-deduplication.feature: the scenarios enter through Test design's ProposeTrafficExamplesUseCase, which
// reads the candidates of ListTrafficCandidatesUseCase, and read the proposal back through RetrieveProposalUseCase, wired
// as the composition root wires them; the exchanges come from Traffic observation's ListObservedExchangesUseCase over an
// in-memory log (InMemoryObservedCalls), the contracts from an in-memory Microcks (InMemoryContracts). Scenario names start
// with their number (S1_, S2_).
using Foundry.Application.TeamSpace;
using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Foundry.UnitTest.TrafficReception;
using Reqnroll;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.TrafficDeduplication;

[Binding]
public sealed class TrafficDeduplicationSteps
{
    private const string ProposalName = "traffic-api-pastry";
    private const string OutsideContract = "OutsideContract";

    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly ApiIdentity ApiPastry = ApiIdentity.Of("API Pastry", "2.0");
    private static readonly MediaType Json = new("application/json");

    private readonly InMemoryObservedCalls traffic = new();
    private readonly InMemoryContracts contracts = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly ListTrafficCandidatesUseCase listTrafficCandidates;
    private readonly ProposeTrafficExamplesUseCase proposeTrafficExamples;
    private readonly RetrieveProposalUseCase retrieveProposal;

    private ProposalReviewViewModel? proposal;
    private ApiTrafficCandidates? candidates;

    public TrafficDeduplicationSteps()
    {
        var trafficCandidates = TrafficProposalWiring.Sources(contracts, contractReader, traffic);
        listTrafficCandidates = new ListTrafficCandidatesUseCase(trafficCandidates, new NoGraphQlTraffic(), Contributor.OfTheTeam);
        proposeTrafficExamples = new ProposeTrafficExamplesUseCase(
            new TrafficCandidateSources(trafficCandidates, new NoGraphQlTraffic()),
            new DisplayNameApiExamplesWriter(),
            new TeamGenerationSettings(new TeamSpaceSettings(new InMemoryTeamFolder(), new NoTeamAiChoices())),
            new SeededDrawSource(), Contributor.OfTheTeam);
        retrieveProposal = new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam);
    }

    [Given(@"^API Pastry 2\.0, commune, dont « GET /pastry/\{name\} » répond 200 une pâtisserie de taille S, M ou L, ou 404, et « POST /order » crée une commande, 201 ou 400$")]
    public void ApiPastryWithItsSizes()
    {
        var document = new ContractDocument("API Pastry-2.0.yaml", "contrat API Pastry 2.0 de Microcks");
        contracts.ImportApi(ApiPastry, document);
        contractReader.Prepare(document.Name, PastryContract());
    }

    [Given(@"^payments-team a observé ces appels :$")]
    public void PaymentsTeamObservedTheseCalls(DataTable calls)
    {
        foreach (var call in calls.Rows)
        {
            traffic.Receive(
                PaymentsTeam,
                int.Parse(call["appels"], CultureInfo.InvariantCulture),
                call["requête"],
                int.Parse(call["statut"], CultureInfo.InvariantCulture),
                call["corps de requête"].Trim(),
                call["corps de réponse"].Trim());
        }
    }

    [When(@"^Claire demande les exemples d'API Pastry 2\.0 depuis le trafic$")]
    public async Task ClaireAsksForTheExamplesFromTraffic()
    {
        candidates = (await listTrafficCandidates.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken)).Apis.First(candidate => candidate.Api.Equals(ApiPastry));
        await proposeTrafficExamples.HandleAsync(new ProposeTrafficExamplesQuery(ProposalName, PaymentsTeam, ApiPastry), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken);
        proposal = await retrieveProposal.HandleAsync(new RetrieveProposalQuery(new ProposalId(ProposalName), PaymentsTeam), TestContext.Current.CancellationToken);
    }

    [Then(@"^(\d+) candidats sont proposés :$")]
    public void TheseCandidatesAreProposed(int count, DataTable expected)
    {
        Assert.NotNull(candidates);
        Assert.NotNull(proposal);
        var statuses = candidates.Examples().Stream()
            .ToDictionary(example => example.Operation().Value + " " + example.Name(), example => example.Response().Status);
        var proposed = proposal.Items.Select(item => (IReadOnlyList<string>)
        [
            item.Key.Operation.Value,
            item.Key.ItemName.Value,
            item.RepresentedCalls?.Count.ToString(CultureInfo.InvariantCulture) ?? "aucun",
            statuses.GetValueOrDefault(item.Key.Operation.Value + " " + item.Key.ItemName.Value, "aucun"),
            string.Join(", ", item.Notes.Where(note => note.Reason == OutsideContract).Select(note => note.Path)),
        ]).ToList();
        var rows = expected.Rows.Select(row => (IReadOnlyList<string>)[.. row.Values.Select(cell => cell.Trim())]).ToList();
        Assert.Equal(rows, proposed);
        Assert.Equal(count, proposed.Count);
    }

    [Then(@"^chaque candidat cite l'algorithme « (\S+) (\S+) »$")]
    public void EachCandidateCitesTheAlgorithm(string algorithm, string version)
    {
        Assert.NotNull(candidates);
        Assert.NotNull(proposal);
        var cited = new AlgorithmReference(algorithm, int.Parse(version[1..], CultureInfo.InvariantCulture));
        Assert.Equal([cited], proposal.Items.Select(item => item.Algorithm).Distinct());
        Assert.Equal([cited], candidates.Examples().Stream().Select(example => example.Algorithm()).Distinct());
    }

    /// <summary>
    /// API Pastry 2.0 as the scenarios read it: a pastry has a name, a size among S, M and L and a price; reading an
    /// unknown one answers 404; an order names a pastry and a quantity, 201 or 400.
    /// </summary>
    private static RestContract PastryContract()
    {
        var text = Scalar("string", EnumeratedValues.None());
        var pastry = Object(
            ("name", text),
            ("size", Scalar("string", new EnumeratedValues([new ExampleValue("\"S\""), new ExampleValue("\"M\""), new ExampleValue("\"L\"")]))),
            ("price", Scalar("number", EnumeratedValues.None())));
        var order = Object(("pastry", text), ("quantity", Scalar("integer", EnumeratedValues.None())));
        var read = new ContractOperation(
            new OperationKey("GET /pastry/{name}"),
            new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification> { ["name"] = text }), (SchemaSpecification?)null),
                new ResponseSpecifications([JsonResponse(pastry, "200"), ContentResponse.Of("404", null)])));
        var create = new ContractOperation(
            new OperationKey("POST /order"),
            new OperationSpecification(
                new RequestSpecification(ParameterSpecifications.None(), order),
                new ResponseSpecifications([JsonResponse(order, "201"), ContentResponse.Of("400", null)])));
        return new RestContract(ApiPastry, new ContractPaths(new ContractOperations([read, create])));
    }

    private static ResponseSpecification JsonResponse(SchemaSpecification schema, string status) =>
        ContentResponse.Of(status, new DeclaredContent(Json, new BodySpecification(schema, DeclaredExamples.None())));

    private static SchemaSpecification Scalar(string type, EnumeratedValues values) =>
        new(new DeclaredValues(null, values), new SchemaStructure(SchemaType.Of(type), SchemaMembers.None()));

    private static SchemaSpecification Object(params (string Name, SchemaSpecification Schema)[] properties) =>
        new(
            DeclaredValues.None(),
            new SchemaStructure(
                SchemaType.Of("object"),
                new SchemaMembers(
                    new Properties(properties.Select(property => KeyValuePair.Create(property.Name, property.Schema)), properties.Select(property => property.Name)),
                    null)));
}
