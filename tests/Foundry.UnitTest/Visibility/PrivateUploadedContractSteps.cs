using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.SharedKernel.Events;
using Foundry.UnitTest.ApiDeletions;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.ContractAudits;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveredExamples;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.Proposal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Reqnroll;

// Bindings of private-uploaded-contract.feature: a contract brought under the name of an API private to another team (A5.3, NFR-A02), at the
// use-case level, over the ports the modules of the host compose (CatalogueOfTheModules): the real ownership, catalogue, journals of the
// visibility and of the assignments, and team folders. Microcks, the forge and the delivery checks are doubles.
namespace Foundry.UnitTest.Visibility;

[Binding]
[Scope(Tag = "private-uploaded-contract")]
public sealed class PrivateUploadedContractSteps : IDisposable
{
    private const string Bindings = "payments-team=acme/payments-api,orders-team=acme/orders-api";
    private static readonly ItemName Nominal = new("nominal");
    private static readonly OperationKey Operation = new("GET /scores");

    private readonly ContractsOfTheRepository repository = new();
    private readonly AnsweringForge forge = new();
    private readonly InMemoryMicrocks microcks = new();
    private readonly Dictionary<string, string> answers = [];
    private CatalogueOfTheModules? host;
    private SignedInUser? person;
    private Exception? refusal;
    private object? answered;

    private CatalogueOfTheModules Host => host!;

    private TeamSpaceId Space => person!.TeamSpaces()[0];

    /// <summary>The repository bound to the space the person acts in.</summary>
    private string Repository => "acme/" + Space.Value.Replace("-team", "-api", StringComparison.Ordinal);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => host?.Dispose();

    [Given(@"^(?:Karim|Inès), membre de (\S+)$")]
    public void MemberOf(string teamSpace) => MemberOfSpaces(teamSpace);

    [Given(@"^Karim, membre de (\S+) et de (\S+)$")]
    public void MemberOfTwo(string teamSpace, string other) => MemberOfSpaces(teamSpace, other);

    /// <summary>The person of these team spaces, who acts in the first.</summary>
    private void MemberOfSpaces(params string[] teamSpaces)
    {
        var teamSpace = teamSpaces[0];
        person = SignedInUser.MemberOf(teamSpaces);
        host = new CatalogueOfTheModules(person, Bindings, services =>
        {
            services.AddSingleton<IRepositoryContractsGateway>(repository);
            services.AddSingleton<IPullRequestForgeGateway>(forge);
            services.AddSingleton<IPullRequestMergesGateway>(forge);
            services.AddSingleton<IMicrocksExamplesGateway>(microcks);
            services.AddSingleton<IAsyncDeliveryChecks>(new ScriptedDeliveryChecks());
            services.AddSingleton<IDeliveryChecks>(provider => provider.GetRequiredService<IAsyncDeliveryChecks>());
            services.AddSingleton<IRejectionFilter>(new LineRejectionFilter());
            services.AddSingleton<IGapFillingLog>(new NoGapFillingLog());
            services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        });
        // The seed, without which nothing is generated; the repositories and the automatic merge of the team.
        var settings = Directory.CreateDirectory(Path.Combine(Host.TeamSpaces, teamSpace, ".foundry"));
        File.WriteAllText(Path.Combine(settings.FullName, "config.yaml"),
            "seed: 5\nconfidenceThreshold: 0.90\nautoAccept: true\nautoMerge: true\nrepositories:\n  github:\n    - " + Repository + "\n");
    }

    [Given(@"^« ([^»]+) » (\S+), (privée|interne), est de payments-team (par son dépôt|par affectation d'un administrateur)$")]
    public async Task ApiOfPayments(string api, string version, string visibility, string attachment)
    {
        var assigned = attachment != "par son dépôt";
        Host.Holds(api, version, assigned ? "acme/shared-apis" : "acme/payments-api");
        microcks.Import(ApiIdentity.Of(api, version), [new ReviewItemKey(Operation, Nominal)]);
        await Host.ReadsMicrocksAsync(1);
        if (assigned)
        {
            using var scope = Host.Provider.CreateScope();
            await new AssignApiUseCase(Host.Port<IAssignmentJournalGateway>(), Host.Port<IAssignmentSources>(), Host.Clock, SignedInUser.Administrator(),
                    scope.ServiceProvider.GetRequiredService<IDomainEventPublisher>())
                .HandleAsync(new AssignApiCommand(new ApiAssignmentDecisionId(Guid.NewGuid()), api, "payments-team", new PartnersRead([]), "Nadia"), Token);
        }

        if (visibility == "privée")
        {
            await new ChooseApiVisibilityUseCase(Host.Port<IKeptCatalogueGateway>(), Host.Port<IApiVisibilityJournalGateway>(), Host.Clock, SignedInUser.ManagerOf("payments-team"))
                .HandleAsync(new ChooseApiVisibilityCommand(new VisibilityDecisionId(Guid.NewGuid()), new ApiName(api), ApiVisibility.Private, "Inès"), Token);
        }

        await Host.ReadsMicrocksAsync(1);
    }

    [When(@"^Karim (.+) « ([^»]+) » (\S+), puis « ([^»]+) » (\S+)$")]
    public async Task KarimAsksTwice(string request, string first, string firstVersion, string second, string secondVersion)
    {
        await AskAsync(request, ApiIdentity.Of(first, firstVersion));
        await AskAsync(request, ApiIdentity.Of(second, secondVersion));
    }

    [When(@"^(?:Karim|Inès) ((?:envoie|ouvre|lit)[^«]+) « ([^»]+) » (\S+)$")]
    public async Task Asks(string request, string api, string version) =>
        refusal = await Record.ExceptionAsync(async () => answered = await RequestAsync(request, ApiIdentity.Of(api, version)));

    [Then(@"^il reçoit pour « ([^»]+) » la même réponse que pour « ([^»]+) »$")]
    public void TheSameAnswer(string hidden, string unknown) => Assert.Equal(answers[unknown], answers[hidden]);

    [Then(@"^rien, dans cette réponse, ne nomme (\S+)$")]
    public void NothingNames(string teamSpace) => Assert.All(answers.Values, answer => Assert.DoesNotContain(teamSpace, answer, StringComparison.OrdinalIgnoreCase));

    [Then(@"^Foundry refuse : « ([^»]+) » appartient à (\S+)$")]
    public void RefusedAsOwned(string api, string teamSpace)
    {
        var owned = Assert.IsType<ApiOwnedByAnotherTeamException>(refusal);
        Assert.Equal((api, teamSpace), (owned.Api.Name.Value, Assert.Single(owned.Owner.Teams).Value));
    }

    [Then(@"^la proposition d'exemples de « ([^»]+) » (\S+) est créée$")]
    public void TheProposalIsCreated(string api, string version)
    {
        Assert.Null(refusal);
        var proposed = Assert.IsType<ProposedExamples>(answered);
        Assert.Equal((api, version), (proposed.ApiName, proposed.ApiVersion));
        Assert.NotEmpty(proposed.Items);
    }

    [Then("l'exemple livré est présent dans Microcks")]
    public void TheDeliveredExampleIsInMicrocks()
    {
        Assert.Null(refusal);
        Assert.Equal("imported", Assert.IsType<DeliveredExampleEntry>(answered).Microcks!.Import);
    }

    /// <summary>
    /// What Karim is answered for this API, whether a refusal, with the team it names, or a result, the name of the API and the slug of its
    /// files replaced, so that the answers of two names compare.
    /// </summary>
    private async Task AskAsync(string request, ApiIdentity api)
    {
        string answer;
        try
        {
            answer = JsonSerializer.Serialize(await RequestAsync(request, api));
        }
        catch (ApiOwnedByAnotherTeamException refused)
        {
            answer = $"{refused.GetType().Name}: {string.Join(",", refused.Owner.Teams.Select(team => team.Value))}";
        }

        answers[api.Name.Value] = answer
            .Replace(api.Name.Value, "<api>", StringComparison.Ordinal)
            .Replace(ApiSlug.Of(api).Value, "<slug>", StringComparison.Ordinal);
    }

    private Task<object?> RequestAsync(string request, ApiIdentity api) => request switch
    {
        "envoie le contrat de" => AsObject(UploadAsync(api)),
        "désigne dans son dépôt le contrat de" => AsObject(FromTheRepositoryAsync(api)),
        "envoie avec ses scénarios le contrat de" => AsObject(Host.Port<ProposeScenarioExamplesUseCase>()
            .HandleAsync(new GenerateExamplesFromScenariosQuery("p-1", Space, Contract(api), [new FeatureDocument("scores.feature", Scenarios)]), Token).AsTask()),
        "fait combler par l'IA les manques du contrat de" => FillsAsync(api),
        "envoie avec un document Arazzo le contrat de" => AsObject(Host.Port<GenerateArazzoExamplesUseCase>()
            .GenerateAsync(new GenerateArazzoExamplesQuery(new ProposalId("p-1"), Space, Contract(api), new ArazzoDocument("scores.arazzo.yaml", Arazzo)), Token).AsTask()),
        "compose les workflows des scénarios du contrat de" => AsObject(Host.Port<IDesignScenarioWorkflows>()
            .ScenarioWorkflowsOfAsync(Space, Published(api), [new PublishedFeatureDocument("scores.feature", Scenarios)], Token).AsTask()),
        "compose les workflows du trafic du contrat de" => AsObject(Host.Port<IDesignTrafficWorkflows>()
            .TrafficWorkflowsOfAsync(Space, Published(api), new PublishedCorrelation("X-Correlation-Id", false), Token).AsTask()),
        "ouvre la pull request d'une proposition sur" => OpensThePullRequestAsync(api),
        "laisse Foundry fusionner la pull request d'une proposition sur" => MergesAsync(api),
        "lit les exemples livrés de" => ReadsTheDeliveredExamplesAsync(api),
        _ => throw new ArgumentOutOfRangeException(nameof(request), request, null),
    };

    private static async Task<object?> AsObject<T>(Task<T> task) => await task;

    private Task<ProposedExamples> UploadAsync(ApiIdentity api) =>
        Host.Port<ProposeContractExamplesUseCase>().HandleAsync(new GenerateExamplesQuery("p-1", Space, Contract(api), []), Token).AsTask();

    private Task<ProposedExamples> FromTheRepositoryAsync(ApiIdentity api)
    {
        repository.Holds(Contract(api));
        var location = ContractLocation.Of(Forge.GitHub, Repository, "main", "openapi.yaml");
        return Host.Port<ProposeRepositoryContractExamplesUseCase>().HandleAsync(new ProposeRepositoryContractExamplesQuery("p-1", Space, location, []), Token).AsTask();
    }

    private async Task<object?> FillsAsync(ApiIdentity api)
    {
        await Host.Port<FillExampleGapsUseCase>()
            .HandleAsync(new FillExampleGapsCommand(new ProposalId("p-1"), Space, new ExampleGapSource.Upload(Contract(api)), [], default), Token);
        return "filled";
    }

    /// <summary>A proposal of this API opened in the team space of Karim, its one example accepted by the rule of the team.</summary>
    private async Task<ProposalId> SubmittedAsync(ApiIdentity api)
    {
        var id = new ProposalId(ApiSlug.Of(api).Value);
        await Host.Port<SubmitProposalUseCase>().HandleAsync(new SubmitProposalCommand(id, Space, api.Name.Value, api.Version.Value, id.Value,
            [new SubmittedFile("examples/" + id.Value + ".examples.yaml", LineRejectionFilter.Line(new ReviewItemKey(Operation, Nominal)))],
            [new ReviewItemDraft(Operation, Nominal.Value, "nominal", null, [new ValueDraft("response.body.score", "42", "contract")], [])]), Token);
        return id;
    }

    private async Task<object?> OpensThePullRequestAsync(ApiIdentity api)
    {
        var id = await SubmittedAsync(api);
        using var scope = Host.Provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<OpenPullRequestUseCase>()
            .HandleAsync(new OpenPullRequestCommand(id, Space, RepositoryBranch.Of(Forge.GitHub, Repository, "main"), new Reviewer("Karim")), Token);
        return "pull request opened";
    }

    private async Task<object?> MergesAsync(ApiIdentity api)
    {
        var id = await SubmittedAsync(api);
        await Host.Port<ApproveProposalUseCase>().HandleAsync(new ApproveProposalCommand(id, Space), Token);
        var merged = forge.Merged;
        var location = new PullRequestLocation(new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, Repository, "main"), new BranchName("foundry/" + id.Value)),
            new Uri("https://git.acme.example/pull/1"), new PullRequestPin("1", new MergeCommit("a1b2c3d")));
        await Host.Port<MergeAutomaticallyUseCase>().ScheduleAsync(new ScheduleAutomaticMergeCommand(id, Space, location), Token);
        Assert.True(forge.Merged > merged, "The pull request was not merged.");
        return "merged";
    }

    /// <summary>An example of this API delivered by Karim's team space, which a pass then reads in Microcks.</summary>
    private async Task<object?> ReadsTheDeliveredExamplesAsync(ApiIdentity api)
    {
        await OpensThePullRequestAsync(api);
        await Host.Port<ReadMicrocksExamplesUseCase>().HandleAsync(new ReadMicrocksExamplesCommand(PassId.New()), Token);
        var listed = await Host.Port<ListDeliveredExamplesUseCase>().HandleAsync(new ListDeliveredExamplesQuery(Space), Token);
        return listed.Entries.Single(entry => entry.Api == api.Name.Value);
    }

    private static PublishedContractDocument Published(ApiIdentity api) => new(Contract(api).Name, Contract(api).Content);

    private const string Scenarios = "Feature: Scores\n  Scenario: Lire les scores\n    When GET /scores\n    Then 200\n";

    private const string Arazzo = """
        arazzo: 1.0.0
        info: { title: Scores, version: 1.0.0 }
        sourceDescriptions:
          - { name: scores, url: ./openapi.yaml, type: openapi }
        workflows:
          - workflowId: readScores
            steps:
              - stepId: read
                operationId: readScores
                successCriteria:
                  - condition: $statusCode == 200
        """;

    private static ContractDocument Contract(ApiIdentity api) => new("openapi.yaml", $$"""
        openapi: 3.0.3
        info: { title: {{api.Name.Value}}, version: {{api.Version.Value}} }
        paths:
          /scores:
            get:
              operationId: readScores
              responses:
                '200':
                  description: ok
                  content:
                    application/json:
                      schema: { type: object, required: [score], properties: { score: { type: integer, example: 42 } } }
        """);

    /// <summary>The repository of Karim's team, which holds the contract given last.</summary>
    private sealed class ContractsOfTheRepository : IRepositoryContractsGateway
    {
        private ContractDocument? held;

        public void Holds(ContractDocument contract) => held = contract;

        public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) => new(held);
    }

    /// <summary>A forge that opens every pull request, says it ready and merges it.</summary>
    private sealed class AnsweringForge : IPullRequestForgeGateway, IPullRequestMergesGateway
    {
        public int Merged { get; private set; }

        public ValueTask<bool> CloseAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<OpenedPullRequest> OpenAsync(Foundry.Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken) =>
            new(new OpenedPullRequest(new Uri("https://git.acme.example/pull/1"), delivery.Branch(), new PullRequestPin("1", new MergeCommit("a1b2c3d"))));

        public ValueTask<Uri?> AddressOfAsync(RepositoryName repository, BranchName head, CancellationToken cancellationToken) => new((Uri?)null);

        public ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
            new(new ForgePullRequestStatus(pullRequest.Pin().Number, "a1b2c3d", MergeReadiness.Ready, ""));

        public ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken)
        {
            Merged++;
            return new(new ForgeMergeResult(ForgeMergeOutcome.Merged, "c0ffee"));
        }
    }
}
