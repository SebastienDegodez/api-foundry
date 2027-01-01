using Foundry.UnitTest.TrafficDeduplication;
using Foundry.UnitTest.Authorization;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.UnitTest.TeamSpace;
using Foundry.Application.Traffic;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
// Bindings of flow-binding.feature: the Collector's exports are kept in the in-memory FlowTraffic as the OTLP reception
// keeps them; the scenarios enter through Test design's BindTrafficFlowsUseCase and TrafficCandidates, Contract
// governance's AuditContractsUseCase, ListContractAuditsUseCase, ListContractSourcesUseCase and ContractCorrectionAnswers,
// wired to Team context's published queries as the composition root wires them. Microcks, the repository, the bindings and
// the audits are the in-memory CorrectionSources; the team's .foundry/mappings.yaml and config.yaml are maps. The team's
// allowed repositories are left out: only the pull request of a correction reads them (OpenContractCorrectionPullRequest,
// EP-011-S13 #312), no scenario of this feature.
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.ContractAudits;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TrafficReception;
using Reqnroll;
using static Foundry.Application.ContractAudits.ContractSourceListViewModel;
using static Foundry.Application.Design.TrafficFlowBindingsViewModel;
using ContractReferences = Foundry.Domain.Contract.ContractReferences;
using Foundry.Application.TeamSpace;

namespace Foundry.UnitTest.FlowBindings;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class FlowBindingSteps
{
    private const string File = "openapi.yaml";

    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly RepositoryName OrderRepository = new(Forge.GitHub, "payments/order-api");
    private static readonly ContractLocation Location = ContractLocation.Of(Forge.GitHub, OrderRepository.Value, "main", File);
    private static readonly OperationKey ReadOrder = new("GET /orders/{orderId}");
    private static readonly OperationKey CreateOrder = new("POST /orders");
    private static readonly Dictionary<string, string> Rules = new(StringComparer.Ordinal)
    {
        ["son service.name"] = "service-name",
        ["un label Microcks"] = "microcks-label",
        ["une correspondance de l'équipe"] = "team-mapping",
    };

    private readonly CorrectionSources sources = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly FlowTraffic traffic = new();
    private readonly Dictionary<TeamSpaceId, List<TrafficMapping>> mappings = [];
    private readonly Dictionary<TeamSpaceId, PrimarySource> designations = [];

    private readonly BindTrafficFlowsUseCase bindTrafficFlows;
    private readonly ListTrafficCandidatesUseCase listTrafficCandidates;
    private readonly AuditContractsUseCase auditContracts;
    private readonly ListContractAuditsUseCase listAudits;
    private readonly ContractCorrectionAnswers correctContract;
    private readonly ListContractSourcesUseCase listSources;

    private Exception? refusal;
    private ContractSourceListViewModel? listed;

    public FlowBindingSteps()
    {
        var ownership = new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader());
        var declaredFiles = new TeamSpaceContracts(sources);
        var teamContracts = new TeamContractSourcesReader(ownership, sources, new TeamDeclaredContractFiles(declaredFiles), sources,
                sources, sources);
        var primarySource = new TeamPrimarySources(new TeamSpacePrimarySources(new Designations(designations)));
        var observedExchanges = new ObservedTrafficExchanges(new TrafficObservations(traffic, traffic, traffic));
        var trafficMappings = new TeamTrafficMappings(new TeamSpaceMappings(new NoTeamMappings(), new InMemoryTrafficMappings(mappings)));
        var divergences = new TrafficDesignSourceReader(
            teamContracts,
            contractReader,
            sources,
            trafficMappings,
            observedExchanges,
            new NoPathDecisions());
        bindTrafficFlows = new BindTrafficFlowsUseCase(divergences, new NoGraphQlTraffic(), Contributor.OfTheTeam);
        listTrafficCandidates = new ListTrafficCandidatesUseCase(divergences, new NoGraphQlTraffic(), Contributor.OfTheTeam);
        var ownedAudits = new OwnedAuditSourceReader(sources, new OwnedApisOfDesign(ownership), new TeamDeclaredRepositories(declaredFiles), primarySource);
        auditContracts = new AuditContractsUseCase(new AuditContractSourceReader(ownedAudits, new DesignTeamContracts(new TeamContractsOfDesign(teamContracts)), sources, new TeamAuditRuleChoices(new TeamSpaceAuditRules(new NoAuditRuleChoices()))), new StoppedClock(), sources, sources, Contributor.OfTheTeam);
        listAudits = new ListContractAuditsUseCase(ownedAudits, Contributor.OfTheTeam);
        correctContract = new ContractCorrectionAnswers(
            ownedAudits,
            new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)),
            new DesignTeamContracts(new TeamContractsOfDesign(new TeamContractSourcesReader(ownership, sources,
                    new TeamDeclaredContractFiles(declaredFiles), sources, sources, sources))),
            sources,
            sources);
        listSources = new ListContractSourcesUseCase(new DesignTeamContracts(new TeamContractsOfDesign(teamContracts)), sources, primarySource, sources, Contributor.OfTheTeam);
    }

    [Given(@"^API Pastry 2\.0, avec « GET /pastry/\{name\} », et Order API 1\.3, avec « GET /orders/\{id\} », importées dans Microcks sans dépôt, donc communes$")]
    public void TwoCommonApis()
    {
        ImportCommon("API Pastry", "2.0", "GET /pastry/{name}");
        ImportCommon("Order API", "1.3", "GET /orders/{id}");
    }

    [Given(@"^(.+) (\d+\.\d+), avec « (GET [^»]+) », importée dans Microcks sans dépôt$")]
    public void ACommonApi(string name, string version, string operation)
    {
        ImportCommon(name, version, operation);
    }

    [Given(@"^(.+) (\d+\.\d+), avec « (GET [^»]+) », importée dans Microcks depuis le dépôt ([^ ]+) que l'administrateur lie à ([^ ]+)$")]
    public void AnApiOfAnotherTeam(string name, string version, string operation, string repository, string team)
    {
        var api = ImportCommon(name, version, operation);
        sources.ImportFrom(api, new RepositoryName(Forge.GitHub, repository));
        sources.Bind(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, repository[..repository.IndexOf('/', StringComparison.Ordinal)] + "/*"));
    }

    [Given(@"^le label « foundry-service-name=([^»]+) » posé sur (.+) (\d+\.\d+) par son APIMetadata dans Microcks$")]
    public void ALabel(string service, string name, string version)
    {
        sources.Label(ApiIdentity.Of(name, version), "foundry-service-name=" + service.Trim());
    }

    [Given(@"^le label « ([^»=]+) » posé avec « ([^»]+) » sur (.+) (\d+\.\d+)$")]
    public void ANamedLabel(string label, string value, string name, string version)
    {
        sources.Label(ApiIdentity.Of(name, version), label + "=" + value);
    }

    [Given(@"^le fichier \.foundry/mappings\.yaml de payments-team qui rattache « ([^»]+) » à (.+) (\d+\.\d+)$")]
    public void AMappingLine(string service, string name, string version)
    {
        if (!mappings.TryGetValue(PaymentsTeam, out var lines))
        {
            mappings[PaymentsTeam] = lines = [];
        }
        lines.Add(new TrafficMapping(service.Trim(), ApiIdentity.Of(name, version)));
    }

    [Given(@"^Order API 1\.3, avec la référence mal orthographiée, importée dans Microcks et dans « openapi\.yaml » du dépôt payments/order-api de payments-team$")]
    public void OrderApiInBothSources()
    {
        var content = CorrectedContracts.WithBothDefects();
        var outline = CorrectedContracts.Outline(0, CorrectedContracts.Adress, false);
        sources.ImportApi(CorrectedContracts.OrderApi, "Order API-1.3.yaml", content, outline);
        sources.ImportFrom(CorrectedContracts.OrderApi, OrderRepository);
        sources.SetUp(PaymentsTeam, new TeamSetup(new ContractSource(OrderRepository, new ContractFilePattern(File)), new DeliveryPlan(DeliveryChannel.Named("zip"), null)));
        sources.Bind(PaymentsTeam, new RepositoryScope(Forge.GitHub, "payments/*"));
        sources.Commit(Location, content, outline);
        sources.Revise(content, CorrectedContracts.Corrected());
        contractReader.Prepare("Order API-1.3.yaml", ContractMother.RestContract("Order API 1.3", [new OperationKey("GET /orders/{id}")]));
        contractReader.Prepare(File, ContractMother.RestContract("Order API 1.3", [new OperationKey("GET /orders/{id}")]));
        sources.Shape(content, Shape([CreateOrder, ReadOrder]));
    }

    [Given(@"^la copie « openapi\.yaml » du dépôt qui ne déclare plus « GET /orders/\{orderId\} »$")]
    public void TheRepositoryCopyNoLongerDeclaresTheRead()
    {
        var content = CorrectedContracts.WithBothDefects() + "# GET /orders/{orderId} removed\n";
        sources.Commit(Location, content, CorrectedContracts.Outline(0, CorrectedContracts.Adress, false));
        sources.Shape(content, Shape([CreateOrder]));
    }

    [Given(@"^une seconde copie « openapi-copy\.yaml » de la même version dans le dépôt$")]
    public void ASecondRepositoryCopyOfTheSameVersion()
    {
        var content = CorrectedContracts.WithBothDefects() + "# second copy\n";
        sources.SetUp(PaymentsTeam, new TeamSetup(
            new ContractSource(OrderRepository, new ContractFilePattern("{openapi,openapi-copy}.yaml")),
            new DeliveryPlan(DeliveryChannel.Named("zip"), null)));
        sources.Commit(ContractLocation.Of(Forge.GitHub, OrderRepository.Value, "main", "openapi-copy.yaml"), content,
            CorrectedContracts.Outline(0, CorrectedContracts.Adress, false));
        sources.Revise(content, CorrectedContracts.Corrected());
        sources.Shape(content, Shape([CreateOrder, ReadOrder]));
        contractReader.Prepare("openapi-copy.yaml", ContractMother.RestContract("Order API 1.3", [new OperationKey("GET /orders/{id}")]));
    }

    [Given(@"^la copie « openapi\.yaml » du dépôt dont Foundry ne sait pas lire la forme$")]
    public void TheRepositoryCopyHasAnUnreadableShape()
    {
        var content = CorrectedContracts.WithBothDefects() + "# shape unreadable\n";
        sources.Commit(Location, content, CorrectedContracts.Outline(0, CorrectedContracts.Adress, false));
        sources.Unreadable(content);
    }

    [Given(@"^(.+) (\d+\.\d+) importée dans Microcks, que Foundry ne sait pas lire$")]
    public void AnUnreadableApi(string name, string version) =>
        sources.ImportBroken(ApiIdentity.Of(name.Trim(), version), name.Trim() + "-" + version + ".yaml");

    [Then(@"^(.+) (\d+\.\d+) a pour source primaire « ([^»]+) » et pour source secondaire « ([^»]+) », non comparée$")]
    public void TheSecondaryIsNotCompared(string name, string version, string primary, string secondary)
    {
        Assert.Equal([primary.Trim(), secondary.Trim(), NotCompared, 0], SourcesOf(name, version));
    }

    [Then(@"^aucune source de (.+) (\d+\.\d+) n'est listée$")]
    public void NoSourceOfTheApiIsListed(string name, string version)
    {
        Assert.DoesNotContain(name.Trim() + " " + version, Listed().Apis.Select(api => api.ApiName + " " + api.ApiVersion));
    }

    [Then(@"^(.+) (\d+\.\d+) a pour source primaire « ([^»]+) » et pour sources secondaires « ([^»]+) » et « ([^»]+) »$")]
    public void TheApiHasTwoSecondaries(string name, string version, string primary, string first, string second)
    {
        Assert.Equal(
            [[primary.Trim(), first.Trim()], [primary.Trim(), second.Trim()]],
            Listed().Apis.Where(api => api.ApiName == name.Trim() && api.ApiVersion == version)
                .Select(api => (IReadOnlyList<string>)[api.Primary.Key, api.Secondary?.Key ?? string.Empty]).ToList());
    }

    [Given(@"^le fichier \.foundry/mappings\.yaml de payments-team qui rattache chacun des services « svc-1 » à « svc-(\d+) » à (.+) (\d+\.\d+)$")]
    public void ManyMappingLines(int last, string name, string version)
    {
        foreach (var index in Enumerable.Range(1, last))
        {
            AMappingLine("svc-" + index, name, version);
        }
    }

    [Given(@"^la copie « openapi\.yaml » du dépôt passée à (.+) (\d+\.\d+)$")]
    public void TheRepositoryCopyMovesToAnotherVersion(string name, string version)
    {
        var content = CorrectedContracts.WithBothDefects() + "# " + name + " " + version + "\n";
        var outline = CorrectedContracts.Outline(0, CorrectedContracts.Adress, false);
        sources.Commit(Location, content, new ContractOutline(ApiIdentity.Of(name.Trim(), version), outline.Body));
        sources.Revise(content, CorrectedContracts.Corrected());
        sources.Shape(content, Shape([CreateOrder, ReadOrder]));
    }

    [Given(@"^Microcks qui ne répond plus aux lectures des flux$")]
    public void MicrocksStopsAnswering()
    {
        sources.StopMicrocks();
    }

    [Then(@"^le trafic non rattaché de payments-team ne dit d'aucune ligne qu'elle nomme une API inconnue$")]
    public async Task NoUnmatchedFlowNamesAnUnknownApi()
    {
        Assert.Empty((await Bindings()).Unmatched.Select(flow => flow.UnknownApi).OfType<string>());
    }

    [Given(@"^la configuration de payments-team qui désigne Microcks source primaire$")]
    public void MicrocksIsDesignatedPrimary()
    {
        designations[PaymentsTeam] = PrimarySource.Microcks;
    }

    [Given(@"^l'audit des contrats de payments-team qu'Inès lance$")]
    public async Task InesAuditsTheContracts()
    {
        await auditContracts.AuditAsync(PaymentsTeam, TestContext.Current.CancellationToken);
    }

    // The step ends with an optional group « sur l'hôte … »; Reqnroll passes no argument for a group that did not take
    // part (a parameter count mismatch), so the expression is bound twice, without and with the host.
    [When(@"^le Collector de payments-team exporte (\d+) lectures? « GET ([^»]+) » du service « ([^»]+) »$")]
    public void TheCollectorExports(int reads, string path, string service)
    {
        traffic.Export(PaymentsTeam, reads, path.Trim(), service.Trim(), null);
    }

    [When(@"^le Collector de payments-team exporte (\d+) lectures? « GET ([^»]+) » du service « ([^»]+) » sur l'hôte « ([^»]+) »$")]
    public void TheCollectorExportsOnAHost(int reads, string path, string service, string host)
    {
        traffic.Export(PaymentsTeam, reads, path.Trim(), service.Trim(), host.Trim());
    }

    [When(@"^le Collector de payments-team exporte 1 lecture « GET ([^»]+) » de chacun des services « svc-1 » à « svc-(\d+) »$")]
    public void TheCollectorExportsManyServices(string path, int last)
    {
        foreach (var index in Enumerable.Range(1, last))
        {
            traffic.Export(PaymentsTeam, 1, path.Trim(), "svc-" + index, null);
        }
    }

    [When(@"^« ([^»]+) » reçoit (\d+) lectures « GET ([^»]+) » sur l'hôte « ([^»]+) »$")]
    public void AServiceIsReadOnAHost(string service, int reads, string path, string host)
    {
        traffic.Append(PaymentsTeam, FlowReads.Of(reads, path, new ReadBy(service, host, null)));
    }

    [When(@"^« ([^»]+) » en version « ([^»]+) » reçoit (\d+) lectures « GET ([^»]+) »$")]
    public void AVersionIsRead(string service, string version, int reads, string path)
    {
        traffic.Append(PaymentsTeam, FlowReads.Of(reads, path, new ReadBy(service, null, version)));
    }

    [When(@"^« ([^»]+) » en version « ([^»]+) » reçoit (\d+) lectures « GET ([^»]+) » sur l'hôte « ([^»]+) »$")]
    public void AVersionIsReadOnAHost(string service, string version, int reads, string path, string host)
    {
        traffic.Append(PaymentsTeam, FlowReads.Of(reads, path, new ReadBy(service, host, version)));
    }

    [When(@"^un service sans nom reçoit (\d+) lectures « GET ([^»]+) » sur l'hôte « ([^»]+) »$")]
    public void AnUnnamedServiceIsReadOnAHost(int reads, string path, string host)
    {
        traffic.Append(PaymentsTeam, FlowReads.Of(reads, path, new ReadBy(null, host, null)));
    }

    [When(@"^Karim importe un fichier HAR d'une lecture « GET ([^»]+) »$")]
    public void KarimImportsAHarFile(string path)
    {
        traffic.Append(PaymentsTeam, FlowReads.Imported(path));
    }

    [When(@"^Inès demande la correction de la copie « ([^»]+) »$")]
    public async Task InesAsksForTheCorrectionOfTheCopy(string contract)
    {
        try
        {
            await correctContract.CorrectAsync(new CorrectContractQuery(PaymentsTeam, contract.Trim()), TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is not OutOfMemoryException)
        {
            refusal = refused;
        }
    }

    [When(@"^Inès liste les sources des contrats de payments-team$")]
    public async Task InesListsTheSources()
    {
        listed = await listSources.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken);
    }

    [Then(@"^le flux « ([^»]+) » est rattaché à (.+) (\d+\.\d+) par (son service\.name|un label Microcks|une correspondance de l'équipe), avec (\d+) échanges$")]
    public async Task TheFlowIsBound(string service, string name, string version, string rule, int exchanges)
    {
        Assert.Equal([new BoundFlowView(service.Trim(), Rules[rule], exchanges)], Api((await Bindings()), name, version).Flows);
    }

    [When(@"^le Collector de payments-team exporte (\d+) lectures? « GET ([^»]+) » sans service\.name$")]
    public void TheCollectorExportsUnnamed(int reads, string path)
    {
        traffic.Export(PaymentsTeam, reads, path.Trim(), string.Empty, null);
    }

    [Then(@"^le trafic de payments-team ne donne aucun candidat$")]
    public async Task NoCandidate()
    {
        Assert.Empty((await listTrafficCandidates.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken)).Apis);
    }

    [Then(@"^le trafic non rattaché de payments-team compte (\d+) échanges sans service\.name$")]
    public async Task UnnamedExchangesAreCounted(int exchanges)
    {
        Assert.Equal(exchanges, (await Bindings()).Unnamed);
    }

    [Then(@"^le trafic non rattaché de payments-team est vide$")]
    public async Task NoUnmatchedTraffic()
    {
        var bindings = await Bindings();
        Assert.Equal(0, bindings.Unmatched.Count + bindings.Unlisted + bindings.Unnamed);
    }

    [Then(@"^les candidats du trafic de payments-team ne concernent que (.+) (\d+\.\d+), avec (\d+) candidats?$")]
    public async Task TheCandidatesConcernOnly(string name, string version, int candidates)
    {
        Assert.Equal(
            [ApiIdentity.Of(name, version) + " " + candidates],
            (await listTrafficCandidates.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken)).Apis.Select(api => api.Api + " " + api.Examples().Stream().LongCount()));
    }

    internal async Task TheUnmatchedTrafficIs(params UnmatchedFlowView[] flows) => Assert.Equal(flows, (await Bindings()).Unmatched);

    internal async Task TheApiListsItsFlows(string name, string version, params BoundFlowView[] flows) =>
        Assert.Equal(flows, Api(await Bindings(), name, version).Flows);

    [Then(@"^(.+) (\d+\.\d+) annonce les correspondances « ([^»]+) » et « ([^»]+) »$")]
    public async Task TheApiAnnouncesItsCorrespondences(string name, string version, string first, string second)
    {
        Assert.Equal(
            [first.Trim(), second.Trim()],
            Api((await Bindings()), name, version).Correspondences.Select(correspondence => correspondence.Rule + ":" + correspondence.Name));
    }

    [Then(@"^la correction est refusée : « ([^»]+) » est une source secondaire, sa source primaire est « ([^»]+) »$")]
    public void TheCorrectionIsRefused(string contract, string primary)
    {
        var secondary = Assert.IsType<ContractIsSecondarySourceException>(refusal);
        Assert.Equal([contract.Trim(), primary.Trim()], new[] { secondary.Contract, secondary.Primary });
        refusal = null;
    }

    [Then(@"^la correction de « ([^»]+) » corrige la référence mal orthographiée$")]
    public async Task TheCorrectionOfThePrimaryCorrectsTheReference(string contract)
    {
        var correction = await correctContract.CorrectAsync(new CorrectContractQuery(PaymentsTeam, contract.Trim()), TestContext.Current.CancellationToken);
        var reference = correction.Corrections.First(view => view.Citation == "audit.references v1");
        Assert.Equal([FindingCorrectionViewModel.Corrected, CorrectedContracts.Address], new[] { reference.Outcome, reference.Correction });
    }

    [Then(@"^l'audit montre « ([^»]+) » secondaire et « ([^»]+) » primaire$")]
    public async Task TheAuditShowsTheRoles(string secondary, string primary)
    {
        var roles = await Roles();
        Assert.Equal(["secondary", "primary"], new[] { roles.GetValueOrDefault(secondary.Trim()), roles.GetValueOrDefault(primary.Trim()) });
    }

    [Then(@"^(.+) (\d+\.\d+) a pour source primaire « ([^»]+) » et pour source secondaire « ([^»]+) », qui en diffère sur (\d+) opérations?$")]
    public void TheSecondaryDiffers(string name, string version, string primary, string secondary, int operations)
    {
        Assert.Equal([primary.Trim(), secondary.Trim(), Differs, operations], SourcesOf(name, version));
    }

    [Then(@"^(.+) (\d+\.\d+) a pour seule source « ([^»]+) »$")]
    public void TheApiHasOneSource(string name, string version, string primary)
    {
        Assert.Equal([primary.Trim(), string.Empty, NotCompared, 0], SourcesOf(name, version));
    }

    [Then(@"^l'audit montre « ([^»]+) » sans copie dans Microcks et « ([^»]+) » primaire$")]
    public async Task TheAuditShowsARepositoryCopyAlone(string alone, string primary)
    {
        var roles = await Roles();
        Assert.Equal(["no-microcks-copy", "primary"], new[] { roles.GetValueOrDefault(alone.Trim()), roles.GetValueOrDefault(primary.Trim()) });
    }

    [Then(@"^(.+) (\d+\.\d+) a pour source primaire « ([^»]+) » et pour source secondaire « ([^»]+) », identique$")]
    public void TheSecondaryIsInSync(string name, string version, string primary, string secondary)
    {
        Assert.Equal([primary.Trim(), secondary.Trim(), InSync, 0], SourcesOf(name, version));
    }

    [Then(@"^le trafic non rattaché de payments-team liste « ([^»]+) » sur l'hôte « ([^»]+) », avec (\d+) échanges$")]
    public async Task TheUnmatchedTrafficListsTheFlow(string service, string host, int exchanges)
    {
        Assert.Equal([new UnmatchedFlowView(service.Trim(), host.Trim(), exchanges, null)], (await Bindings()).Unmatched);
    }

    [Then(@"^le trafic non rattaché de payments-team liste « ([^»]+) » sur l'hôte « ([^»]+) », avec (\d+) échanges, et sur l'hôte « ([^»]+) », avec (\d+) échanges?$")]
    public async Task TheUnmatchedTrafficListsEachHost(string service, string firstHost, int firstExchanges, string secondHost, int secondExchanges)
    {
        Assert.Equal(
            [new UnmatchedFlowView(service, firstHost, firstExchanges, null), new UnmatchedFlowView(service, secondHost, secondExchanges, null)],
            (await Bindings()).Unmatched);
    }

    [Then(@"^aucun flux n'est rattaché$")]
    public async Task NoFlowIsBound()
    {
        Assert.Empty((await Bindings()).Apis.SelectMany(api => api.Flows).Select(flow => flow.Service));
    }

    [Then(@"^le trafic non rattaché de payments-team liste « ([^»]+) » et « ([^»]+) »$")]
    public async Task TheUnmatchedTrafficListsBoth(string first, string second)
    {
        Assert.Equal([first.Trim(), second.Trim()], (await Bindings()).Unmatched.Select(flow => flow.Service));
    }

    [Then(@"^(.+) (\d+\.\d+) n'est pas parmi les contrats que payments-team voit rattachés$")]
    public async Task TheApiIsNotAmongTheBoundContracts(string name, string version)
    {
        var bindings = await Bindings();
        Assert.False(bindings.Apis.Count == 0, "the team's own and common contracts are listed");
        Assert.DoesNotContain(name + " " + version, bindings.Apis.Select(api => api.ApiName + " " + api.ApiVersion));
    }

    [Then(@"^le trafic non rattaché de payments-team liste (\d+) flux, de « ([^»]+) » à « ([^»]+) », et en compte (\d+) de plus$")]
    public async Task TheUnmatchedTrafficIsBounded(int count, string first, string last, int more)
    {
        var bindings = await Bindings();
        IReadOnlyList<string> services = [.. bindings.Unmatched.Select(flow => flow.Service)];
        Assert.Equal(
            [count, first.Trim(), last.Trim(), more],
            new object[] { services.Count, services.Count == 0 ? string.Empty : services[0], services.Count == 0 ? string.Empty : services[^1], bindings.Unlisted });
    }

    [Then(@"^le trafic non rattaché de payments-team dit que la ligne de « ([^»]+) » nomme (.+), une API inconnue$")]
    public async Task TheUnmatchedFlowNamesAnUnknownApi(string service, string api)
    {
        Assert.Equal(
            [api.Trim()],
            (await Bindings()).Unmatched.Where(flow => flow.Service == service.Trim()).Select(flow => flow.UnknownApi));
    }

    [Then(@"^(.+) (\d+\.\d+) liste (\d+) flux rattachés, de « ([^»]+) » à « ([^»]+) », et en compte (\d+) de plus$")]
    public async Task TheBoundFlowsAreBounded(string name, string version, int count, string first, string last, int more)
    {
        var api = Api((await Bindings()), name, version);
        IReadOnlyList<string> services = [.. api.Flows.Select(flow => flow.Service)];
        Assert.Equal(
            [count, first.Trim(), last.Trim(), more],
            new object[] { services.Count, services.Count == 0 ? string.Empty : services[0], services.Count == 0 ? string.Empty : services[^1], api.Unlisted });
    }

    private async Task<TrafficFlowBindingsViewModel> Bindings() => await bindTrafficFlows.BindAsync(PaymentsTeam, TestContext.Current.CancellationToken);

    private static ApiCorrespondenceView Api(TrafficFlowBindingsViewModel bindings, string name, string version) =>
        bindings.Apis.FirstOrDefault(api => api.ApiName == name.Trim() && api.ApiVersion == version)
            ?? throw new Xunit.Sdk.XunitException(name + " " + version + " is not among " + string.Join(", ", bindings.Apis));

    private ContractSourceListViewModel Listed() => listed ?? throw new InvalidOperationException("the sources were not listed");

    private async Task<Dictionary<string, string>> Roles()
    {
        var roles = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var summary in (await listAudits.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken)).Contracts)
        {
            roles[summary.Key] = summary.Role;
        }
        return roles;
    }

    private object[] SourcesOf(string name, string version)
    {
        var view = Listed().Apis.FirstOrDefault(api => api.ApiName == name.Trim() && api.ApiVersion == version)
            ?? throw new Xunit.Sdk.XunitException(name + " " + version + " is not among " + string.Join(", ", Listed().Apis));
        return [view.Primary.Key, view.Secondary?.Key ?? string.Empty, view.Comparison, view.Operations];
    }

    private ApiIdentity ImportCommon(string name, string version, string operation)
    {
        var api = ApiIdentity.Of(name.Trim(), version);
        var artifact = api.Name.Value + "-" + version + ".yaml";
        sources.ImportApi(api, artifact, "contrat " + api.DisplayName(), new ContractOutline(api, new OutlineBody(
            new OperationOutlines([]), new ContractTerms(new ContractReferences([], []), new PropertyNames([])))));
        contractReader.Prepare(artifact, ContractMother.RestContract(api.DisplayName(), [new OperationKey(operation.Trim())]));
        return api;
    }

    private static ContractShape Shape(IReadOnlyList<OperationKey> operations) =>
        new(new ContractVersion("1.3.0"), new ShapeFacts(operations.Select(operation => new ShapeFact(FactPlace.Of(operation), Facet.Of(FacetKind.Operation)))));

    /// <summary>The source each team designates primary in its <c>config.yaml</c>: its repository unless designated.</summary>
    private sealed class Designations(Dictionary<TeamSpaceId, PrimarySource> designations) : ITeamContractSourcesGateway
    {
        public ValueTask<global::Foundry.Domain.SharedKernel.PrimarySource> PrimarySourceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(PrimarySource(teamSpaceId));

        public PrimarySource PrimarySource(TeamSpaceId teamSpaceId) =>
            designations.GetValueOrDefault(teamSpaceId) ?? Foundry.Domain.SharedKernel.PrimarySource.Git;
    }

    /// <summary>The section <c>traffic</c> of each team's <c>.foundry/mappings.yaml</c>.</summary>
    private sealed class InMemoryTrafficMappings(Dictionary<TeamSpaceId, List<TrafficMapping>> mappings) : ITeamTrafficMappingsGateway
    {
        public ValueTask<TrafficMappings> TrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Traffic(teamSpaceId));

        public TrafficMappings Traffic(TeamSpaceId teamSpaceId) => new([.. mappings.GetValueOrDefault(teamSpaceId) ?? []]);
    }

    private sealed class NoAuditRuleChoices : ITeamAuditRulesGateway
    {
        public ValueTask<AuditRuleChoices?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Read(teamSpaceId));

        public AuditRuleChoices? Read(TeamSpaceId teamSpaceId) => null;
    }
}
