using Foundry.UnitTest.ApiAssignments;
using Foundry.UnitTest.Authorization;
using Foundry.Infrastructure.ImportedApis;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
// Bindings of api-ownership.feature and api-owner-unknown.feature: the API ownership rule at the use-case level (§11
// Isolation, E1.1, E1.5, E1.9). An API belongs to the team space an administrator bound the repository of its Microcks
// importer to; every team reads every API; only a team the owner admits changes it and sees its audit; an API without an
// owner is common. The steps of the scenarios that generate examples or send a contract file go through
// ProposeImportedApiExamplesUseCase, ProposeContractExamplesUseCase and ProposeScenarioExamplesUseCase, with the in-memory
// proposal store; those that fill the gaps by the AI go through FillExampleGapsUseCase. The correction (ContractCorrectionAnswers, EP-010-S04) is bound.
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.ImportedApis;
using Foundry.Application.Proposal;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.ContractAudits;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

namespace Foundry.UnitTest.ApiOwnerships;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class ApiOwnershipSteps
{
    private const string Common = "commune";

    private static readonly string[] SharingTeams = ["payments-team", "shipping-team"];

    private readonly OwnershipSources sources = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly Dictionary<string, ApiIdentity> outlined = [];
    private readonly ListImportedApisUseCase listImportedApis;
    private readonly ProposeImportedApiExamplesUseCase proposeExamples;
    private readonly IOwnedApis rights;
    private readonly ProposeContractExamplesUseCase proposeFileExamples;
    private readonly ProposeScenarioExamplesUseCase proposeScenarioExamples;
    private readonly AskedGaps gaps = new();
    private readonly FillExampleGapsUseCase fillExampleGaps;
    private readonly ListContractAuditsUseCase listAudits;
    private readonly AuditContractsUseCase auditContracts;
    private readonly RetrieveContractAuditUseCase retrieveAudit;
    private readonly ContractCorrectionAnswers correctContract;
    private readonly Dictionary<TeamSpaceId, AuditOverviewViewModel> audited = [];
    private IReadOnlyList<ImportedApiOwnership> listed = [];
    private Func<Task>? refused;

    public ApiOwnershipSteps()
    {
        var repositoryOwners = new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources));
        var ownership = new OwnedApis(sources, repositoryOwners, contractReader, Assigned.Nothing);
        var declaredFiles = new TeamSpaceContracts(sources);
        var primary = new TeamPrimarySources(new TeamSpacePrimarySources(new GitIsPrimary()));
        var owned = new OwnedAuditSourceReader(sources, new OwnedApisOfDesign(ownership), new TeamDeclaredRepositories(declaredFiles), primary);
        listImportedApis = new ListImportedApisUseCase(new DesignImportedApiOwnerships(new OwnedApisOfDesign(ownership)));
        // The generation of the proposals reads the real ownership of the instance: the ownership rule refuses before it.
        // The repository and team reads are not made by an imported API or a contract file (null).
        var generation = new ExampleGenerationSourceReader(
            new ExampleGenerationReads(new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())), contractReader,
                new ExamplesNamedAfterTheApi(), new SeededDrawSource(), AlgorithmCatalog.Of([])),
            new ExampleOwnershipReads(ownership, repositoryOwners, new UnreadTeamRepositoryReads(), new UnreadRepositoryContracts(), sources),
            new UnreadScenarioLinks());
        proposeExamples = new ProposeImportedApiExamplesUseCase(generation, new NoGapAnswers(), Contributor.OfTheTeam);
        rights = ownership;
        proposeFileExamples = new ProposeContractExamplesUseCase(generation, new NoGapAnswers(), Contributor.OfTheTeam);
        fillExampleGaps = new FillExampleGapsUseCase(generation, gaps, gaps, Contributor.OfTheTeam);
        proposeScenarioExamples = ScenarioExampleProposals.Of(
            new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())),
            contractReader,
            new ScenarioLinkSourcesReader(new TeamGherkinMappings(new TeamSpaceMappings(new NoMappings(), new NoTeamTrafficMappings())), new NoScenarioRead()),
            new ExamplesNamedAfterTheApi(),
            new SeededDrawSource(),
            rights);
        listAudits = new ListContractAuditsUseCase(owned);
        auditContracts = new AuditContractsUseCase(new AuditContractSourceReader(owned, new DesignTeamContracts(new TeamContractsOfDesign(new TeamContractSourcesReader(ownership, sources, new TeamDeclaredContractFiles(declaredFiles), sources, sources, sources))), new OutlinesOfSteps(outlined), new TeamAuditRuleChoices(new TeamSpaceAuditRules(new NoAuditRuleChoices()))), new StoppedClock(), sources, new IgnoredLog(), Contributor.OfTheTeam);
        retrieveAudit = new RetrieveContractAuditUseCase(owned);
        correctContract = new ContractCorrectionAnswers(
            owned,
            new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)),
            new DesignTeamContracts(new TeamContractsOfDesign(new TeamContractSourcesReader(ownership, sources,
                    new TeamDeclaredContractFiles(declaredFiles), sources, sources, sources))),
            new OutlinesOfSteps(outlined),
            new UnchangedEditor());
    }

    [Given(@"l'administrateur lie les dépôts « payments\/* » à payments-team et « shipping\/* » à shipping-team")]
    public void TheAdministratorBindsTheRepositories()
    {
        Bind("payments-team", "payments/*");
        Bind("shipping-team", "shipping/*");
    }

    [Given(@"ces API importées dans Microcks :")]
    public void TheseApisImportedInMicrocks(DataTable apis)
    {
        foreach (var row in apis.Rows)
        {
            ImportApi(Api(row["API"]), OwnershipSources.Repository(row["dépôt de l'importeur"]) is { } repository ? [repository] : [], Labels(row));
        }
    }

    [Given(@"l'administrateur lie aussi le dépôt « {word} » à {word}")]
    public void TheAdministratorAlsoBinds(string repository, string team) => Bind(team, repository);

    [Given(@"{word} {word} {word} importée dans Microcks depuis le dépôt « {word} »")]
    public void AnApiImportedFrom(string name, string apiName, string version, string repository) =>
        ImportApi(ApiIdentity.Of(name + " " + apiName, version), Repositories(repository), []);

    [Given(@"l'administrateur lie les dépôts Azure DevOps « {word} » à {word}")]
    public void TheAdministratorBindsAzureDevOpsRepositories(string repositories, string team) =>
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.AzureDevOps, repositories)));

    [Given(@"{word} {word} {word} importée dans Microcks depuis le dépôt Azure DevOps « {word} »")]
    public void AnApiImportedFromAzureDevOps(string name, string apiName, string version, string repository) =>
        ImportApi(ApiIdentity.Of(name + " " + apiName, version), [new RepositoryName(Forge.AzureDevOps, repository)], []);

    [When(@"{word} liste les API de Microcks")]
    public async Task ATeamListsTheApis(string team) => listed = (await listImportedApis.ListAsync(TestContext.Current.CancellationToken)).Apis;

    [Then(@"{word} voit ces API :")]
    public void TheTeamSeesTheseApis(string team, DataTable expected)
    {
        var caller = new TeamSpaceId(team);
        Assert.Equal(
            expected.Rows.Select(row => new List<string> { row["API"], row["propriétaire"], row["modifiable"], string.Join(',', Labels(row)) }).ToList(),
            listed.Select(owned => new List<string> { owned.Api.DisplayName(), Owner(owned), Modifiable(owned, caller), string.Join(',', owned.Labels) }).ToList());
    }

    [When(@"{word} génère les exemples de {word} {word} {word}")]
    public async Task ATeamGeneratesTheExamples(string team, string name, string apiName, string version)
    {
        var api = ApiIdentity.Of(name + " " + apiName, version);
        var caller = new TeamSpaceId(team);
        await Attempt(() => proposeExamples.HandleAsync(new ProposeImportedApiExamplesQuery(team + "-" + api.Name.Value, caller, api, []), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken));
    }

    [Then(@"la génération est refusée : {word} {word} {word} appartient à {word}")]
    public async Task TheGenerationIsRefused(string name, string apiName, string version, string owner) =>
        await AssertRefused(ApiIdentity.Of(name + " " + apiName, version), owner);

    [Then(@"{word} n'a aucune proposition")]
    public void TheTeamHasNoProposal(string team) => Assert.Empty(proposals.AllIn(new TeamSpaceId(team)));

    [Then(@"payments-team et shipping-team ont chacune une proposition de Payment API 2.1")]
    public async Task BothTeamsHaveAProposal()
    {
        List<ApiIdentity> apis = [];
        foreach (var team in SharingTeams)
        {
            var review = await new RetrieveProposalUseCase(proposals)
                .HandleAsync(new RetrieveProposalQuery(new ProposalId(team + "-Payment API"), new TeamSpaceId(team)), TestContext.Current.CancellationToken);
            apis.Add(review.Subject.Api);
        }

        Assert.Equal([Api("Payment API 2.1"), Api("Payment API 2.1")], apis);
    }

    [When(@"{word} envoie le contrat d'Order API 1.3 en fichier")]
    public async Task ATeamSendsTheOrderContractAsAFile(string team) =>
        await Attempt(() => proposeFileExamples.HandleAsync(new GenerateExamplesQuery(team + "-file", new TeamSpaceId(team), Contract(Api("Order API 1.3")), []), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken));

    [When(@"{word} envoie le contrat d'Order API 1.3 avec ses scénarios Gherkin")]
    public async Task ATeamSendsTheOrderContractWithItsScenarios(string team) =>
        await Attempt(() => proposeScenarioExamples.HandleAsync(
            new GenerateExamplesFromScenariosQuery(team + "-scenarios", new TeamSpaceId(team), Contract(Api("Order API 1.3")), new ValueList<FeatureDocument>([])),
            TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken));

    // S13_L'IA ne comble pas les manques d'une API d'une autre équipe, importée ou envoyée en fichier
    [When(@"{word} fait combler par l'IA les manques de {word} {word} {word}")]
    public async Task ATeamFillsTheGapsOfAnImportedApi(string team, string name, string apiName, string version) =>
        await Attempt(async () => await fillExampleGaps.HandleAsync(new FillExampleGapsCommand(new ProposalId(team + "-gaps"), new TeamSpaceId(team),
            new ExampleGapSource.ImportedApi(ApiIdentity.Of(name + " " + apiName, version)), [], AiRegeneration.NotRequested), TestContext.Current.CancellationToken));

    [When(@"{word} fait combler par l'IA les manques du contrat d'Order API 1.3 envoyé en fichier")]
    public async Task ATeamFillsTheGapsOfAContractFile(string team) =>
        await Attempt(async () => await fillExampleGaps.HandleAsync(new FillExampleGapsCommand(new ProposalId(team + "-gaps"), new TeamSpaceId(team),
            new ExampleGapSource.Upload(Contract(Api("Order API 1.3"))), [], AiRegeneration.NotRequested), TestContext.Current.CancellationToken));

    [Then(@"aucun manque n'est demandé à l'IA")]
    public void NoGapIsAsked() => Assert.Equal(0, gaps.Asked);

    [When(@"{word} envoie le contrat de Claims API 0.9 en fichier")]
    public async Task ATeamSendsAContractMicrocksDoesNotHold(string team)
    {
        var claims = Api("Claims API 0.9");
        contractReader.Prepare(OwnershipSources.Artifact(claims), ContractMother.RestContract(claims.DisplayName(), [new OperationKey("GET /claims")]));
        teamFolder.Configure(new TeamSpaceId(team), "4211");
        await Attempt(() => proposeFileExamples.HandleAsync(new GenerateExamplesQuery(team + "-file", new TeamSpaceId(team), Contract(claims), []), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken));
    }

    [Then(@"{word} a une proposition de Claims API 0.9")]
    public async Task TheTeamHasAProposalOfClaims(string team) =>
        Assert.Equal(
            Api("Claims API 0.9"),
            (await new RetrieveProposalUseCase(proposals).HandleAsync(new RetrieveProposalQuery(new ProposalId(team + "-file"), new TeamSpaceId(team)), TestContext.Current.CancellationToken)).Subject.Api);

    [Given(@"{word} a audité ses contrats")]
    [When(@"{word} audite ses contrats")]
    public async Task ATeamAuditsItsContracts(string team)
    {
        var caller = new TeamSpaceId(team);
        audited[caller] = await auditContracts.AuditAsync(caller, TestContext.Current.CancellationToken);
    }

    [Then(@"l'audit de {word} liste {word} {word} {word}, et Payment API 2.1 marquée commune")]
    public void TheAuditListsTheTeamsApiAndTheCommonOne(string team, string name, string apiName, string version) =>
        Assert.Equal(
            [$"{name} {apiName} {version}|False", "Payment API 2.1|True"],
            audited[new TeamSpaceId(team)].Contracts.Select(summary => $"{summary.ApiName} {summary.ApiVersion}|{summary.Common}"));

    [Then(@"payments-team ne trouve pas l'audit de Shipping API 1.0")]
    public async Task PaymentsTeamDoesNotFindTheShippingAudit()
    {
        var shippingKey = audited[new TeamSpaceId("shipping-team")].Contracts.First(summary => summary.ApiName == "Shipping API").Key;
        await Assert.ThrowsAsync<ContractAuditNotFoundException>(async () => await retrieveAudit.RetrieveAsync(new TeamSpaceId("payments-team"), shippingKey, TestContext.Current.CancellationToken));
    }

    [Given(@"un importeur de Microcks importe désormais Payment API 2.1 depuis le dépôt « {word} »")]
    public void AnImporterNowImportsPaymentApiFrom(string repository) =>
        ImportApi(Api("Payment API 2.1"), Repositories(repository), []);

    [When(@"payments-team demande la correction de Payment API 2.1")]
    public void PaymentsTeamAsksForTheCorrection()
    {
        var caller = new TeamSpaceId("payments-team");
        var key = audited[caller].Contracts.Where(summary => summary.ApiName == "Payment API").Select(summary => summary.Key).First();
        refused = async () => await correctContract.CorrectAsync(new CorrectContractQuery(caller, key), TestContext.Current.CancellationToken);
    }

    [Then(@"l'audit de payments-team ne liste plus Payment API 2.1")]
    public async Task TheAuditNoLongerListsPaymentApi() =>
        Assert.Equal(["Order API"], (await listAudits.ListAsync(new TeamSpaceId("payments-team"), TestContext.Current.CancellationToken)).Contracts.Select(summary => summary.ApiName));

    [Then(@"la correction est refusée comme celle d'un audit absent")]
    public async Task TheCorrectionIsRefusedAsAnAbsentAudit() => await Assert.ThrowsAsync<ContractAuditNotFoundException>(refused!);

    [Given(@"un second importeur actif de Microcks importe aussi Order API 1.3 depuis le dépôt « {word} »")]
    public void ASecondImporterAlsoImportsOrderApi(string repository)
    {
        var order = Api("Order API 1.3");
        var first = sources.ImportedApis().First(imported => imported.Api == order);
        sources.ImportApi(new ImportedApi(order, [.. first.Repositories, .. Repositories(repository)], first.Labels));
    }

    [Given(@"{word} {word} {word} importée dans Microcks par l'importeur du dépôt « {word} », dont le dernier import a échoué")]
    public void AnApiOfAnUnlinkedImporter(string name, string apiName, string version, string repository)
    {
        var api = ApiIdentity.Of(name + " " + apiName, version);
        ImportApi(api, [], []);
        sources.ImportApi(new ImportedApi(api, [], [], Repositories(repository)));
    }

    [Given(@"{word} {word} {word} importée dans Microcks par l'importeur du dépôt « {word} », dont le dernier import a échoué, et nommée par l'importeur arrêté du dépôt « {word} »")]
    public void AnApiOfAFailedImporterAndAStoppedOne(string name, string apiName, string version, string failed, string stopped)
    {
        var api = ApiIdentity.Of(name + " " + apiName, version);
        ImportApi(api, [], []);
        sources.ImportApi(new ImportedApi(api, [], [], [.. Repositories(failed), .. Repositories(stopped)]));
    }

    [Given(@"l'importeur du dépôt « {word} », qui peut importer Order API 1.3, a échoué son dernier import")]
    public void AnotherImporterOfOrderApiFailed(string repository)
    {
        var order = sources.ImportedApis().First(imported => imported.Api == Api("Order API 1.3"));
        sources.ImportApi(new ImportedApi(order.Api, order.Repositories, order.Labels, Repositories(repository)));
    }

    [Then(@"{word} voit ces propriétaires :")]
    public void TheTeamSeesTheseOwners(string team, DataTable expected)
    {
        var caller = new TeamSpaceId(team);
        Assert.Equal(
            expected.Rows.Select(row => new List<string> { row["API"], row["propriétaire"], row["modifiable"] }).ToList(),
            listed.Select(owned => new List<string> { owned.Api.DisplayName(), OwnerOrUnknown(owned), Modifiable(owned, caller) }).ToList());
    }

    [When(@"{word} envoie en fichier le contrat de {word} {word} {word}")]
    public void ATeamSendsAContractAsAFile(string team, string name, string apiName, string version)
    {
        var api = ApiIdentity.Of(name + " " + apiName, version);
        refused = () => proposeFileExamples.HandleAsync(new GenerateExamplesQuery(team + "-file", new TeamSpaceId(team), Contract(api), []), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken);
    }

    [Then(@"la modification est refusée : le propriétaire de {word} {word} {word} est inconnu")]
    public async Task TheChangeIsRefusedForAnUnknownOwner(string name, string apiName, string version)
    {
        var refusal = await Assert.ThrowsAsync<ApiOwnerUnknownException>(refused!);
        Assert.Equal(ApiIdentity.Of(name + " " + apiName, version), refusal.Api);
    }

    [Then(@"{word} lit le contrat de {word} {word} {word}")]
    public async Task TheTeamReadsTheContract(string team, string name, string apiName, string version)
    {
        var api = ApiIdentity.Of(name + " " + apiName, version);
        Assert.Equal(OwnershipSources.Content(api), (await new RetrieveImportedContractUseCase(sources).RetrieveAsync(api, TestContext.Current.CancellationToken)).Content);
    }

    private async Task Attempt(Func<Task> change)
    {
        refused = change;
        try
        {
            await change();
            refused = null;
        }
        catch (Exception refusal) when (refusal is ApiOwnedByAnotherTeamException or ApiOwnerUnknownException)
        {
            refused = () => Task.FromException(refusal);
        }
    }

    private static ContractDocument Contract(ApiIdentity api) => new(OwnershipSources.Artifact(api), OwnershipSources.Content(api));

    private async Task AssertRefused(ApiIdentity api, string owner)
    {
        var refusal = await Assert.ThrowsAsync<ApiOwnedByAnotherTeamException>(refused!);
        Assert.Equal(api, refusal.Api);
        Assert.Equal([new TeamSpaceId(owner)], refusal.Owner.Teams);
    }

    private static string Modifiable(ImportedApiOwnership owned, TeamSpaceId caller) => owned.Owner.Admits(caller) ? "oui" : "non";

    private static string OwnerOrUnknown(ImportedApiOwnership owned) => owned.Owner.IsUnknown() ? "inconnu" : Owner(owned);

    private static string Owner(ImportedApiOwnership owned) =>
        owned.Owner.IsCommon() ? Common : string.Join(',', owned.Owner.Teams.Select(team => team.Value));

    private static IReadOnlyList<string> Labels(DataTableRow row) =>
        row.TryGetValue("labels", out var label) && !string.IsNullOrEmpty(label) ? [label] : [];

    private static RepositoryName[] Repositories(string repository) =>
        OwnershipSources.Repository(repository) is { } named ? [named] : [];

    private void Bind(string team, string repository) =>
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, repository)));

    private void ImportApi(ApiIdentity api, IReadOnlyList<RepositoryName> repositories, IReadOnlyList<string> labels)
    {
        sources.ImportApi(new ImportedApi(api, repositories, labels));
        outlined[OwnershipSources.Content(api)] = api;
        contractReader.Prepare(OwnershipSources.Artifact(api), ContractMother.RestContract(api.DisplayName(), [new OperationKey("GET /items")]));
        foreach (var team in SharingTeams)
        {
            teamFolder.Configure(new TeamSpaceId(team), "4211");
        }
    }

    private static ApiIdentity Api(string displayed)
    {
        var matched = DisplayedApi().Match(displayed);
        return ApiIdentity.Of(matched.Groups[1].Value, matched.Groups[2].Value);
    }

    [GeneratedRegex(@"^(.+) (\S+)$")]
    private static partial Regex DisplayedApi();

    private sealed class OutlinesOfSteps(Dictionary<string, ApiIdentity> outlined) : IContractOutlines
    {
        public ContractOutline Outline(string content) =>
            new(outlined[content], new OutlineBody(new OperationOutlines([]), new ContractTerms(new ContractReferences([], []), new PropertyNames([]))));
    }

    /// <summary>Every team holds its repository as the primary source.</summary>
    private sealed class GitIsPrimary : ITeamContractSourcesGateway
    {
        public ValueTask<global::Foundry.Domain.SharedKernel.PrimarySource> PrimarySourceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(PrimarySource(teamSpaceId));

        public PrimarySource PrimarySource(TeamSpaceId teamSpaceId) => Foundry.Domain.SharedKernel.PrimarySource.Git;
    }

    /// <summary>The editor of the scenarios that stop before editing: the text comes back unchanged, no edit refused.</summary>
    private sealed class UnchangedEditor : IContractEditor
    {
        public EditedContract Edit(string content, IReadOnlyList<IContractEdit> edits) => new(content, []);
    }

    /// <summary>The writer of the scenarios: the file is the name of the API (<c>(api, examples) -> api.displayName()</c>).</summary>
    private sealed class ExamplesNamedAfterTheApi : IApiExamplesWriterGateway
    {

        public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) => ValueTask.FromResult(api.DisplayName());
    }

    private sealed class NoMappings : ITeamMappingsGateway
    {
        public ValueTask<GherkinMappings> GherkinAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Gherkin(teamSpaceId));

        public GherkinMappings Gherkin(TeamSpaceId teamSpaceId) => GherkinMappings.None();
    }

    private sealed class NoScenarioRead : IScenarioReaderGateway
    {

        public ValueTask<IReadOnlyList<Scenario>> ReadAsync(FeatureDocument feature, CancellationToken cancellationToken) => ValueTask.FromResult(Read(feature));
        public IReadOnlyList<Scenario> Read(FeatureDocument feature) =>
            throw new InvalidOperationException("no scenario of another team's API is read");
    }

    private sealed class NoAuditRuleChoices : ITeamAuditRulesGateway
    {
        public ValueTask<AuditRuleChoices?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Read(teamSpaceId));

        public AuditRuleChoices? Read(TeamSpaceId teamSpaceId) => null;
    }

    /// <summary>The AI gap filling of the scenarios: counts the requests that reach it, answers none and keeps nothing.</summary>
    private sealed class AskedGaps : IExampleGapFilling, IKeptGapAnswers
    {
        public int Asked { get; private set; }

        public ValueTask<IReadOnlyList<AnsweredGap>> FillAsync(TeamSpaceId teamSpaceId, ExampleDesigner designer, RestContract contract,
            ValueResolution resolution, AiRegeneration regeneration, CancellationToken cancellationToken)
        {
            Asked++;
            return ValueTask.FromResult<IReadOnlyList<AnsweredGap>>([]);
        }

        public ValueTask KeepAsync(ProposalId proposalId, IReadOnlyList<AnsweredGap> answers, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    private sealed class IgnoredLog : IContractAuditLog
    {
        public void LeftOut(string key, string reason)
        {
        }
    }
}
