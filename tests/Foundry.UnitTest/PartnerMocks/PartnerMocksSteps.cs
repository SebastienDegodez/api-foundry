using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.Catalogue;
using Reqnroll;

// Bindings of partner-mocks.feature: the mock of each partner company, at the use-case level (EP-006-S04, FR-604). The catalogue,
// the operations and the contracts kept, the journals, the mocks written and the declaration of the repository are the real
// file adapters, in a temporary directory, and the contract of a mock is written by the real writer; the sandbox repository, its
// CI and Microcks are SandboxDouble. A minute is one pass of the host then one of the CI, by the clock of the test. The lines and
// the refusals are written with the product's French labels (MessageBundle); the dates are read in UTC.
namespace Foundry.UnitTest.PartnerMocks;

[Binding]
[Scope(Tag = "partner-mocks")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class PartnerMocksSteps : IDisposable
{
    private const string Minute = "yyyy-MM-dd HH:mm";
    private const string Team = "payments-team";
    private const int Promised = 15;

    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly PartnerCompany NordaBank = new(new PartnerCompanyId("norda-bank"), "Norda Bank");
    private static readonly ApiName Payments = new("acme-payments");
    private static readonly RepositoryName Sandbox = new(Forge.GitHub, "acme-org/sandbox");

    private readonly string directory = Path.Combine(Path.GetTempPath(), "foundry-partner-mocks-" + Guid.NewGuid().ToString("N"));
    private readonly PassTime clock = new() { Now = At("2026-12-08", "08:00") };
    private readonly PartnersOf companies = new(LumenBank, NordaBank);
    private readonly TeamsKnown teams = new(Team);
    private readonly SandboxDouble sandbox = new();
    private readonly UnreadableJournal journal;
    private readonly FileCatalogueStore catalogue;
    private readonly FileVisibilityJournal visibilities;
    private readonly AssignmentJournal assignments;
    private readonly VisibleKeptCatalogue kept;
    private readonly FileApiOperationsStore operations;
    private readonly FilePartnerMockStore mocks;
    private readonly FileSandboxRepositoryJournal declarations;
    private ProjectPartnerMocksUseCase project;
    private ProjectPartnerMocksUseCase otherReplica;
    private readonly CountedTexts texts;
    private readonly List<ImportedExampleRequest> ofTheDictionary = [];
    private string pushed = string.Empty;
    private Application.Catalogue.PartnerMocks? lost;
    private string? refusal;
    private string? examples;
    private Forge forge = Forge.GitHub;

    public PartnerMocksSteps()
    {
        journal = new UnreadableJournal(new FilePartnerDecisionJournal(directory));
        catalogue = new FileCatalogueStore(directory);
        visibilities = new FileVisibilityJournal(directory);
        assignments = Repositories().Assignments;
        kept = new VisibleKeptCatalogue(new CatalogueOwnedNow(catalogue, new TeamSpaceRepositoryOwners(Repositories())), visibilities);
        operations = new FileApiOperationsStore(directory);
        mocks = new FilePartnerMockStore(directory);
        declarations = new FileSandboxRepositoryJournal(directory);
        texts = new CountedTexts(operations);
        project = Replica();
        otherReplica = Replica();
    }

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Given(@"^Lumen Bank et Norda Bank sont des entreprises partenaires de la plateforme$")]
    public async Task TheCompaniesAreDeclared() =>
        Assert.Equal(["Lumen Bank", "Norda Bank"], (await companies.ReadAsync(Token)).Select(declared => declared.Declared.Company.Name));

    [Given(@"^acme-payments v2\.3\.0 de payments-team a 14 opérations en 3 groupes et 12 exemples vérifiés$")]
    public async Task AcmePaymentsIsServed()
    {
        await ServeAsync("2.3.0");
        var described = await operations.ReadAsync(ApiIdentity.Of(Payments.Value, "2.3.0"), Token);
        Assert.Equal((14, 3, 12), (described!.Operations.Count, described.Operations.Select(operation => operation.Group).Distinct().Count(), MockTrialExamples.Requests.Count));
    }

    [When(@"^la passe du catalogue lit la version 2\.4\.0 que payments-team vient de publier, le (\S+) à (\S+)$")]
    public async Task ANewVersion(string day, string time)
    {
        clock.Now = At(day, time);
        await ServeAsync("2.4.0");
    }

    [Given(@"^le dépôt bac à sable est déclaré et Thomas y a fusionné le workflow$")]
    public async Task TheSandboxIsReady()
    {
        await DeclareAsync(Sandbox);
        await PassAsync();
        sandbox.MergeWorkflow();
    }

    [Given(@"^le mock de (Lumen Bank|Norda Bank) est importé$")]
    public async Task TheMockIsImported(string company)
    {
        if (await declarations.CurrentAsync(Token) is null)
        {
            await TheSandboxIsReady();
        }

        await DecideAsync(company, PartnerDecisionKind.Opening, "2026-12-09", "14:00");
        await WaitAsync(async () => (await LineOfAsync(company))?.Contains("importé", StringComparison.Ordinal) == true);
    }

    [Given(@"^Inès, de payments-team, (ouvre|referme) acme-payments à (Lumen Bank|Norda Bank) le (\S+) à (\S+)$")]
    [When(@"^Inès, de payments-team, (ouvre|referme) acme-payments à (Lumen Bank|Norda Bank) le (\S+) à (\S+)$")]
    public async Task InesDecides(string move, string company, string day, string time)
    {
        await DecideAsync(company, move == "ouvre" ? PartnerDecisionKind.Opening : PartnerDecisionKind.Closing, day, time);
        if (!sandbox.Unavailable)
        {
            await PassAsync();
        }
    }

    [When(@"^Inès, de payments-team, ouvre acme-payments à Lumen Bank le (\S+) à (\S+), deux répliques passant ensemble$")]
    public async Task TwoReplicas(string day, string time)
    {
        await DecideAsync("Lumen Bank", PartnerDecisionKind.Opening, day, time);
        await ProjectAsync();
        await Task.WhenAll(PublishAsync(), PublishAsync());
    }

    [Given(@"^Inès, de payments-team, masque l'opération « ([^»]+) » le (\S+) à (\S+)$")]
    [When(@"^Inès, de payments-team, masque l'opération « ([^»]+) » le (\S+) à (\S+)$")]
    public async Task InesMasksAnOperation(string operation, string day, string time) => await MaskAsync(new MaskedOperation(new OperationKey(operation)), day, time);

    [Given(@"^Inès, de payments-team, masque le champ « ([^»]+) » de la réponse (\d+) de « ([^»]+) » le (\S+) à (\S+)$")]
    [When(@"^Inès, de payments-team, masque le champ « ([^»]+) » de la réponse (\d+) de « ([^»]+) » le (\S+) à (\S+)$")]
    public async Task InesMasksAField(string field, string status, string operation, string day, string time) =>
        await MaskAsync(new MaskedField(new OperationKey(operation), new FieldSpot("response " + status, field)), day, time);

    [When(@"^Inès, de payments-team, rend acme-payments (privée|interne) le (\S+) à (\S+)$")]
    public async Task InesChoosesTheVisibility(string visibility, string day, string time)
    {
        clock.Now = At(day, time);
        await new ChooseApiVisibilityUseCase(kept, visibilities, clock, SignedInUser.ManagerOf(Team))
            .HandleAsync(new ChooseApiVisibilityCommand(new VisibilityDecisionId(Guid.NewGuid()), Payments, visibility == "privée" ? ApiVisibility.Private : ApiVisibility.Internal, "Inès"), Token);
    }

    [Given(@"^Inès, de payments-team, rend acme-payments privée le (\S+) à (\S+), une autre réplique passant seule$")]
    public async Task AnotherReplicaDropsTheMock(string day, string time)
    {
        await InesChoosesTheVisibility("privée", day, time);
        TakeTurns();
        await TheTabHasNoLine();
        TakeTurns();
    }

    [Given(@"^l'onglet n'a plus de ligne « mock Lumen Bank »$")]
    public async Task TheLineIsGone() => Assert.Null(await LineOfAsync("Lumen Bank"));

    [When(@"^les mocks écrits sont perdus$")]
    public async Task TheMocksAreLost()
    {
        lost = await mocks.MocksOfAsync(LumenBank.Id, Token);
        Directory.Delete(Path.Combine(directory, FileCatalogueStore.Folder, "partner-mocks"), recursive: true);
    }

    [Then(@"^la passe suivante les écrit de nouveau$")]
    public async Task TheyAreWrittenAgain()
    {
        await PassAsync();
        Assert.Equal(Assert.Single(lost!.All).Files, Assert.Single((await mocks.MocksOfAsync(LumenBank.Id, Token))!.All).Files);
    }

    [Given(@"^l'application n'a pas le droit « ([^»]+) »$")]
    public void ARightIsMissing(string right) => sandbox.MissingRights.Add(right);

    [Given(@"^le dépôt contient « ([^»]+) »$")]
    public void TheRepositoryHolds(string path) => sandbox.Hold(path);

    [Given(@"^le dépôt est sur Azure DevOps$")]
    public void TheRepositoryIsOnAzureDevOps() => forge = Forge.AzureDevOps;

    [When(@"^Thomas, administrateur, déclare le dépôt « ([^»]+) »$")]
    public async Task ThomasDeclares(string repository)
    {
        try
        {
            await DeclareAsync(new RepositoryName(forge, repository));
            await PassAsync();
        }
        catch (SandboxRightMissingException refused)
        {
            refusal = French.Text(refused.Message, string.Join(", ", refused.Missing));
        }
        catch (SandboxRepositoryNotDedicatedException refused)
        {
            refusal = French.Text(refused.Message, string.Join(", ", refused.Extra));
        }
        catch (SandboxForgeNotServedException refused)
        {
            refusal = French.Text(refused.Message, refused.Forge.DisplayName);
        }
    }

    [When(@"^Thomas fusionne la PR du workflow$")]
    public async Task ThomasMergesTheWorkflow()
    {
        sandbox.MergeWorkflow();
        await PassAsync();
    }

    [Given(@"^les noms des espaces d'équipe ne sont plus lisibles$")]
    public void TheNamesAreUnreadable() => teams.Unreadable = true;

    [Given(@"^la forge ne répond plus$")]
    public void TheForgeIsDown() => sandbox.Unavailable = true;

    [When(@"^la forge répond de nouveau$")]
    public async Task TheForgeIsBack()
    {
        await Assert.ThrowsAsync<SandboxForgeUnavailableException>(PassAsync);
        sandbox.Unavailable = false;
    }

    [Given(@"^le contrôle des PR échoue$")]
    public void ChecksFail() => sandbox.ChecksFail = true;

    [Given(@"^le contrôle des (\d+) prochaines PR n'aboutit pas$")]
    public void TheNextChecksFail(int checks) => sandbox.FailingChecks = checks;

    [Given(@"^le contrôle refuse le mock « ([^»]+) »$")]
    public void TheCheckRefuses(string mock) => sandbox.RefusedMocks.Add(mock);

    [Given(@"^la forge refuse chaque fusion$")]
    public void TheForgeRefusesMerges() => sandbox.RefusesMerges = true;

    [Given(@"^les règles du dépôt demandent autre chose en plus$")]
    public void TheRulesAskForMore() => sandbox.OnceChecked = SandboxProposalState.Held;

    [Given(@"^la dernière déclaration du dépôt n'est plus lisible$")]
    public async Task TheDeclarationIsUnreadable() =>
        await File.AppendAllTextAsync(Path.Combine(directory, FileCatalogueStore.Folder, "sandbox-repository.jsonl"), "{\"id\":\"cut\"}\n", Token);

    [Given(@"^un exemple vérifié « ([^»]+) » de « GET /payments/\{id\} » tire du dictionnaire la valeur « ([^»]+) »$")]
    public async Task AnExampleOfTheDictionary(string name, string value)
    {
        ofTheDictionary.Add(new ImportedExampleRequest("GET /payments/{id}", name, "GET", "/payments/" + value, string.Empty, new Dictionary<string, string>(), string.Empty)
        {
            Response = new ImportedExampleResponse("200", $$"""{"id":"{{value}}","amount":1}"""),
        });
        await ServeAsync("2.3.0");
    }

    [When(@"^Microcks ne répond plus$")]
    public void MicrocksIsDown() => sandbox.MicrocksUnavailable = true;

    [When(@"^le journal des décisions n'est plus lisible pendant (\d+) minutes$")]
    public async Task TheJournalIsUnreadable(int minutes)
    {
        journal.Unreadable = true;
        for (var minute = 0; minute < minutes; minute++)
        {
            await Assert.ThrowsAsync<IOException>(ProjectAsync);
            await Assert.ThrowsAsync<IOException>(PublishAsync);
            clock.Now = clock.Now.AddMinutes(1);
            sandbox.Minute(clock.Now);
        }

        journal.Unreadable = false;
    }

    [When(@"^une autre personne pousse « ([^»]+) » sur la PR des mocks$")]
    public void AnotherPersonPushes(string path)
    {
        pushed = sandbox.Main.GetValueOrDefault(path) + "{\"pushed\":true}";
        sandbox.Push(path, pushed);
    }

    [Then(@"^l'onglet montre « ([^»]+) »$")]
    public async Task TheTabShows(string line) => Assert.Contains(line, await LinesAsync());

    [Then(@"^l'onglet montre « ([^»]+) » jusqu'à (?:l'import|la suppression)$")]
    public async Task TheTabShowsUntil(string line)
    {
        var minutes = 0;
        do
        {
            Assert.Contains(line, await LinesAsync());
            await PassAsync();
            minutes++;
        }
        while ((await LinesAsync()).Contains(line));

        Assert.InRange(minutes, 1, Promised);
    }

    [Then(@"^au plus tard (\d+) minutes après, l'onglet montre « ([^»]+) »$")]
    public async Task TheTabShowsWithinTheDelay(int delay, string line) => await WaitAsync(async () => (await LinesAsync()).Contains(line), delay);

    [Then(@"^15 minutes après, l'onglet montre encore « ([^»]+) »$")]
    public async Task TheTabStillShows(string line)
    {
        for (var minute = 0; minute < Promised; minute++)
        {
            await PassAsync();
            Assert.Contains(line, await LinesAsync());
        }
    }

    [Then(@"^au plus tard 15 minutes après, l'onglet n'a plus de ligne « mock Lumen Bank »$")]
    public async Task TheTabHasNoLine() => await WaitAsync(async () => await LineOfAsync("Lumen Bank") is null);

    [Then(@"^au plus tard 15 minutes après, Microcks ne sert plus « ([^»]+) »$")]
    public async Task MicrocksNoLongerServes(string mock) => await WaitAsync(() => Task.FromResult(sandbox.Served!.All(served => served.Name.Value != mock)));

    [Then(@"^le dépôt bac à sable ne contient que le mock « ([^»]+) »$")]
    public void TheRepositoryHoldsOnly(string mock) =>
        Assert.Equal([".github/foundry/mocks.py", ".github/workflows/foundry-mocks.yml", $"mocks/{mock}/examples.yaml", $"mocks/{mock}/openapi.json"], sandbox.Main.Keys);

    [Then(@"^le mock « ([^»]+) » ne cite ni « ([^»]+) » ni « ([^»]+) » ni « ([^»]+) »$")]
    public void TheMockTellsNone(string mock, string first, string second, string third)
    {
        var files = sandbox.Main[$"mocks/{mock}/openapi.json"] + sandbox.Main[$"mocks/{mock}/examples.yaml"];
        Assert.Contains("refunds.cancel", files, StringComparison.Ordinal);
        Assert.Contains("pay_31Fz9c", files, StringComparison.Ordinal);
        Assert.All([first, second, third], told => Assert.DoesNotContain(told, files, StringComparison.OrdinalIgnoreCase));
    }

    [Then(@"^Microcks ne sert plus la version 2\.3\.0 de « ([^»]+) »$")]
    public void OnlyTheNewVersionIsServed(string mock) =>
        Assert.Equal("2.4.0", Assert.Single(sandbox.Served!, served => served.Name.Value == mock).Version.Value);

    [Then(@"^Microcks sert toujours la version 2\.3\.0 de « ([^»]+) »$")]
    public void TheFormerVersionIsServed(string mock) =>
        Assert.Equal("2.3.0", Assert.Single(sandbox.Served!, served => served.Name.Value == mock).Version.Value);

    [Then(@"^Microcks sert « ([^»]+) » et ne sert plus « ([^»]+) »$")]
    public void MicrocksServesTheOther(string mock, string _) => Assert.Equal([mock], sandbox.Served!.Select(served => served.Name.Value));

    [Then(@"^aucune PR n'est ouverte ni fusionnée, et Microcks sert toujours « ([^»]+) »$")]
    public void NothingMoved(string mock)
    {
        Assert.Empty(sandbox.Open);
        Assert.Single(sandbox.Merged);
        Assert.Equal([mock], sandbox.Served!.Select(served => served.Name.Value));
    }

    [Then(@"^une seule PR est ouverte, celle du workflow, que Foundry ne fusionne pas$")]
    public async Task OnlyTheWorkflow()
    {
        for (var minute = 0; minute < Promised; minute++)
        {
            await PassAsync();
        }

        Assert.StartsWith("foundry/workflow-", Assert.Single(sandbox.Open), StringComparison.Ordinal);
        Assert.Equal((1, 0), (sandbox.Opened, sandbox.Main.Count));
    }

    [Then(@"^une seule PR est ouverte, celle des mocks, et rien n'est fusionné$")]
    public void OnlyTheMocks()
    {
        Assert.Equal(["foundry/mocks"], sandbox.Open);
        // The pull request of the workflow, merged by Thomas, then this one.
        Assert.Equal((2, 0), (sandbox.Opened, sandbox.Merged.Count));
    }

    [Then(@"^une seule PR est ouverte, celle du mock « ([^»]+) »(|, et rien n'est fusionné)$")]
    public void OnlyTheMock(string mock, string nothing)
    {
        Assert.Equal(["foundry/mock-" + mock], sandbox.Open);
        Assert.True(nothing.Length == 0 || sandbox.Merged.Count == 0);
    }

    [Then(@"^l'Administration dit que cette PR est en attente$")]
    public async Task ThePullRequestIsPending() => Assert.True(Assert.Single((await AdministrationAsync()).Repository!.MocksPullRequests).Pending);

    [Then(@"^l'Administration dit que la déclaration n'est plus lisible$")]
    public async Task TheDeclarationIsToldUnreadable() => Assert.Equal(new SandboxRepositoryViewModel(null, true), await AdministrationAsync());

    [Then(@"^l'Administration montre le dépôt « ([^»]+) »$")]
    public async Task TheRepositoryIsShown(string repository) => Assert.Equal(repository, (await AdministrationAsync()).Repository!.Name);

    [When(@"^(\d+) passes ont lieu sans que rien ne change, par deux répliques à tour de rôle$")]
    public async Task NothingChanges(int passes)
    {
        texts.Reads = 0;
        for (var pass = 0; pass < passes; pass++)
        {
            TakeTurns();
            await PassAsync();
        }
    }

    [Then(@"^aucun contrat n'est relu$")]
    public void NoContractIsRead() => Assert.Equal(0, texts.Reads);

    [Then(@"^le contrat est relu$")]
    public void TheContractIsRead() => Assert.NotEqual(0, texts.Reads);

    [Then(@"^la page de Lumen Bank liste l'exemple « ([^»]+) » et ne montre pas « ([^»]+) »$")]
    public async Task ThePageListsTheExample(string example, string value)
    {
        var views = new FilePartnerCatalogueStore(directory);
        await new ProjectPartnerCataloguesUseCase(kept, PartnerContentOf.Of(operations, teams: TeamNames()), journal, companies, views).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token);
        var content = (await views.ReadAsync(LumenBank.Id, Token))!.Content(Payments)!;
        Assert.Contains(example, content.Examples.All.Select(listed => listed.Example.Name));
        // Nothing the company may read holds the value: its document is all its pages are written from.
        Assert.DoesNotContain(value, await File.ReadAllTextAsync(Path.Combine(directory, FileCatalogueStore.Folder, "partners", LumenBank.Id.Text + ".json"), Token), StringComparison.Ordinal);
    }

    [When(@"^Thomas, administrateur, (rattache|détache) le dépôt « ([^»]+) » (?:à|de) payments-team$")]
    public async Task ThomasMovesARepository(string move, string name)
    {
        var (repository, trace) = (new SpaceRepository(new TeamSpaceId(Team), new RepositoryName(Forge.GitHub, name)), new RepositoryTrace("Thomas", clock.Now));
        await Repositories().RecordAsync(new RepositoryDecisionId(Guid.NewGuid()),
            held => move == "rattache" ? held.Attach(repository, ConfirmedSpaces.None, trace) : held.Detach(repository, trace), Token);
    }

    [When(@"^Thomas, administrateur, affecte acme-payments à (\S+)$")]
    public async Task ThomasAssignsTheApi(string space) => await AssignAsync((held, trace) => held.Assign(new ApiAssignment(Payments, new TeamSpaceId(space)), [], PartnersRead.None, trace));

    [Given(@"^acme-payments, importée sans dépôt rattaché, est affectée à payments-team$")]
    public async Task OwnedByItsAssignmentAlone()
    {
        await catalogue.WriteAsync((await catalogue.ReadAsync(Token))!.WithEach(entry => entry with
        {
            Facts = entry.Facts with { Import = new ApiImport(ApiOwner.Common(), new ImportOrigin(entry.Import.Date, new ImportRepositories(null, new ImportingRepositories([], [])))) },
        }), Token);
        await ThomasAssignsTheApi(Team);
    }

    [Then(@"^acme-payments n'a plus de propriétaire, et 15 minutes après, Microcks sert encore son mock, où Foundry n'a rien écrit$")]
    public async Task ItsMockStays()
    {
        Assert.True((await kept.ReadAsync(Token))!.Entries.Named(Payments)!.Import.Owner.IsCommon());
        var (files, merged) = (sandbox.Main.ToDictionary(), sandbox.Merged.Count);
        for (var minute = 0; minute < Promised; minute++)
        {
            await PassAsync();
        }

        Assert.Equal(files, sandbox.Main);
        Assert.Equal(merged, sandbox.Merged.Count);
        Assert.Contains(sandbox.Served!, served => served.Name.Value == "acme-payments--lumen-bank");
    }

    [When(@"^Thomas, administrateur, retire l'affectation d'acme-payments$")]
    public async Task ThomasWithdrawsTheAssignment() => await AssignAsync((held, trace) => held.Withdraw(Payments, new PartnersOnceWithdrawn([], LoseIt: true), PartnersRead.None, trace));

    [Then(@"^(\S+) ne peut plus ouvrir acme-payments à Norda Bank$")]
    public async Task MayNotOpen(string space) => await Assert.ThrowsAsync<PartnerOpeningReservedToOwnerTeamException>(() => OpenToNordaAsync(space));

    [Then(@"^(\S+) peut ouvrir acme-payments à Norda Bank$")]
    public async Task MayOpen(string space)
    {
        await OpenToNordaAsync(space);
        await WaitAsync(async () => (await LineOfAsync(NordaBank.Name))?.Contains("importé", StringComparison.Ordinal) == true);
    }

    [Then(@"^au plus tard 15 minutes après, le mock « ([^»]+) » ne contient plus « ([^»]+) »$")]
    public async Task TheMockNoLongerHolds(string mock, string value) =>
        await WaitAsync(() => Task.FromResult(!sandbox.Main[$"mocks/{mock}/examples.yaml"].Contains(value, StringComparison.Ordinal)));

    [Then(@"^15 minutes après, le mock « ([^»]+) » ne contient toujours pas « ([^»]+) »$")]
    public async Task TheMockStillHoldsNone(string mock, string value)
    {
        for (var minute = 0; minute < Promised; minute++)
        {
            await PassAsync();
        }

        Assert.DoesNotContain(value, sandbox.Main[$"mocks/{mock}/examples.yaml"], StringComparison.Ordinal);
    }

    [Given(@"^le mock « ([^»]+) » contient « ([^»]+) »$")]
    [Then(@"^le mock « ([^»]+) » contient « ([^»]+) »$")]
    public void TheMockHolds(string mock, string value) => Assert.Contains(value, sandbox.Main[$"mocks/{mock}/examples.yaml"], StringComparison.Ordinal);

    [Then(@"^le mock « ([^»]+) » nomme les types « ([^»]+) »$")]
    public void TheMockNamesTheTypes(string mock, string types) => Assert.Equal(types.Split(", "), TypesOf(mock));

    [Then(@"^au plus tard 15 minutes après, le mock « ([^»]+) » ne nomme plus le type « ([^»]+) »$")]
    public async Task TheMockNoLongerNames(string mock, string type)
    {
        examples = ExamplesOf(mock);
        await WaitAsync(() => Task.FromResult(!TypesOf(mock).Contains(type)));
        Assert.DoesNotContain(type, sandbox.Main[$"mocks/{mock}/openapi.json"], StringComparison.OrdinalIgnoreCase);
    }

    [Then(@"^les exemples du mock « ([^»]+) » n'ont pas changé$")]
    public void TheExamplesAreTheSame(string mock) => Assert.Equal(examples, ExamplesOf(mock));

    [Then(@"^le contenu poussé par cette personne n'a jamais été fusionné$")]
    public void ThePushIsNotMerged() => Assert.All(sandbox.Merged, merged => Assert.DoesNotContain(pushed, merged.Values));

    [Then(@"^la déclaration est refusée avec « ([^»]+) »$")]
    public void TheDeclarationIsRefused(string reason) => Assert.StartsWith(reason, refusal, StringComparison.Ordinal);

    [Then(@"^aucun dépôt bac à sable n'est déclaré$")]
    public async Task NoneIsDeclared() => Assert.Null(await declarations.CurrentAsync(Token));

    [Then(@"^l'onglet dit que Microcks ne répond pas et ne montre aucun mock importé$")]
    public async Task TheTabTellsMicrocksIsDown()
    {
        var tab = await TabAsync();
        Assert.False(tab.MicrocksRead);
        Assert.Equal(PartnerMockStanding.Preparing, Assert.Single(tab.Mocks).Standing);
    }

    private string ExamplesOf(string mock) => sandbox.Main[$"mocks/{mock}/examples.yaml"];

    private IReadOnlyList<string> TypesOf(string mock) =>
        [.. JsonNode.Parse(sandbox.Main[$"mocks/{mock}/openapi.json"])!["components"]!["schemas"]!.AsObject().Select(type => type.Key).Order(StringComparer.Ordinal)];

    private async Task ServeAsync(string version)
    {
        var api = ApiIdentity.Of(Payments.Value, version);
        var text = MockTrialExamples.Contract(version);
        var described = await new PublishedContractTexts(null!, new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance).OperationsAsync(text, Token);
        await operations.WriteAsync(api, described! with { Text = text }, new OperationsTraffic(clock.Now, []), Examples, Token);
        await catalogue.WriteAsync(InternalCatalogue.Of([
            new CatalogueEntry(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(Team)]), new ImportDate(null)))
                .ExaminedAs(ApiExamples.Of(Examples.Select(Delivered))),
        ], clock.Now), Token);
    }

    private IReadOnlyList<ImportedExampleRequest> Examples => [.. MockTrialExamples.Requests, .. ofTheDictionary];

    private async Task<SandboxRepositoryViewModel> AdministrationAsync() =>
        await new ReadSandboxRepositoryUseCase(SignedInUser.Administrator(), new PartnerMockPublicationSources(declarations, mocks, companies, visibilities), sandbox, clock)
            .HandleAsync(new ReadSandboxRepositoryQuery(), Token);

    private DeliveredApiExample Delivered(ImportedExampleRequest example) => new(example.ExampleOf(),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer("boundary-values", example.Response!.Status), new ValueList<string>([ofTheDictionary.Contains(example) ? "dictionary" : "contract"])),
            new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Lucas", clock.Now.AddDays(-1)), clock.Now.AddDays(-1)), new ExampleReplay(ReplayOutcome.Passed, clock.Now.AddHours(-1)))));

    private async Task DeclareAsync(RepositoryName repository) =>
        await new DeclareSandboxRepositoryUseCase(SignedInUser.Administrator(), declarations, sandbox, clock)
            .HandleAsync(new DeclareSandboxRepositoryCommand(new SandboxDeclarationId(Guid.NewGuid()), repository, new PartnerDecider("Thomas")), Token);

    private async Task DecideAsync(string company, PartnerDecisionKind kind, string day, string time)
    {
        clock.Now = At(day, time);
        await new DecidePartnerOpeningUseCase(kept, companies, journal, clock, SignedInUser.ManagerOf(Team)).HandleAsync(new DecidePartnerOpeningCommand(
            new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Payments, (company == LumenBank.Name ? LumenBank : NordaBank).Id), kind), new PartnerDecider("Inès")), Token);
    }

    private Task OpenToNordaAsync(string space) =>
        new DecidePartnerOpeningUseCase(kept, companies, journal, clock, SignedInUser.ManagerOf(space)).HandleAsync(new DecidePartnerOpeningCommand(
            new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Payments, NordaBank.Id), PartnerDecisionKind.Opening), new PartnerDecider("Claire")), Token);

    private Task<ApiAssignmentDecision?> AssignAsync(Func<Foundry.Domain.TeamContext.ApiAssignments, ApiAssignmentTrace, ApiAssignmentDecision> decide) => assignments.RecordAsync(
        new ApiAssignmentDecisionId(Guid.NewGuid()), (held, _) => Task.FromResult(decide(held, new ApiAssignmentTrace("Thomas", clock.Now))), Token);

    private async Task MaskAsync(MaskedPart part, string day, string time)
    {
        clock.Now = At(day, time);
        await new DecidePartnerMaskUseCase(kept, operations, journal, clock, SignedInUser.ManagerOf(Team))
            .HandleAsync(new DecidePartnerMaskCommand(new PartnerDecisionId(Guid.NewGuid()), Payments, part, PartnerMaskKind.Masking, new PartnerDecider("Inès")), Token);
    }

    /// <summary>One pass of the host, then a minute of the CI.</summary>
    private async Task PassAsync()
    {
        await ProjectAsync();
        await PublishAsync();
        clock.Now = clock.Now.AddMinutes(1);
        sandbox.Minute(clock.Now);
    }

    private Task ProjectAsync() => project.HandleAsync(new ProjectPartnerMocksCommand(PassId.New()), Token);

    private async Task PublishAsync() =>
        await new PublishPartnerMocksUseCase(new PartnerMockPublicationSources(declarations, mocks, companies, visibilities), journal, sandbox, clock)
            .HandleAsync(new PublishPartnerMocksCommand(PassId.New()), Token);

    /// <summary>A replica of Foundry on the same folder, with a memory of its own.</summary>
    private ProjectPartnerMocksUseCase Replica() => new(
        kept, new PartnerMockProjectionSources(PartnerContentOf.Of(operations, teams: TeamNames()), texts, declarations, new YamlPartnerMockContracts()), journal, companies, mocks);

    /// <summary>The names no partner reads, those of the repositories attached in the Administration by the real journal.</summary>
    private TeamSpaceNames TeamNames() => new(new NamesOfFiles(teams), Repositories());

    private RepositoryJournal Repositories() => new(new FileRepositoryLines(directory), ConfiguredTeamBindings.Of(null, null), _ => { });

    private void TakeTurns() => (project, otherReplica) = (otherReplica, project);

    private async Task WaitAsync(Func<Task<bool>> reached, int delay = Promised)
    {
        var minutes = 0;
        while (!await reached())
        {
            Assert.True(minutes++ < delay, $"Not within {delay} minutes: " + string.Join(" | ", await LinesAsync()));
            await PassAsync();
        }
    }

    private async Task<PartnerMocksViewModel> TabAsync() =>
        await new ReadPartnerMocksUseCase(kept, new Standings(declarations, mocks, visibilities, sandbox), journal, companies, SignedInUser.ManagerOf(Team))
            .HandleAsync(new ReadPartnerMocksQuery(Payments), Token);

    private async Task<string?> LineOfAsync(string company) => (await LinesAsync()).SingleOrDefault(line => line.StartsWith("mock " + company, StringComparison.Ordinal));

    private async Task<IReadOnlyList<string>> LinesAsync() => [.. (await TabAsync()).Mocks.Select(Line)];

    /// <summary>« mock Lumen Bank importé · v2.3.0 · 2026-12-09 · 14 opérations · 12 exemples vérifiés », as the tab writes it.</summary>
    private static string Line(PartnerMockViewModel mock) => mock.Standing switch
    {
        PartnerMockStanding.AwaitingRepository => French.Text("ui.partners.mock.awaitingRepository", mock.CompanyName),
        PartnerMockStanding.AwaitingWorkflow => French.Text("ui.partners.mock.awaitingWorkflow", mock.CompanyName),
        PartnerMockStanding.Preparing => French.Text("ui.partners.mock.preparing", mock.CompanyName, Said(mock.At, Minute)),
        PartnerMockStanding.Withdrawing => French.Text("ui.partners.mock.withdrawing", mock.CompanyName, Said(mock.At, Minute)),
        _ => French.Text("ui.partners.mock.imported", mock.CompanyName, mock.Served!.Version, Said(mock.At, "yyyy-MM-dd"),
            French.Text("ui.partners.mock.operations.many", mock.Served.Operations), French.Text("ui.partners.mock.examples.many", mock.Served.Examples)),
    };

    private static string Said(DateTimeOffset? at, string format) => at!.Value.ToString(format, CultureInfo.InvariantCulture);

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, Minute, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>What tells how the mocks stand, Microcks and the forge being those of the test.</summary>
    private sealed class Standings(FileSandboxRepositoryJournal declarations, FilePartnerMockStore mocks, FileVisibilityJournal visibilities, SandboxDouble sandbox) : IPartnerMockStandingSources
    {
        public Task<SandboxRepository?> CurrentAsync(CancellationToken cancellationToken) => declarations.CurrentAsync(cancellationToken);

        public Task<Application.Catalogue.PartnerMocks?> MocksOfAsync(PartnerCompanyId company, CancellationToken cancellationToken) => mocks.MocksOfAsync(company, cancellationToken);

        public Task<bool?> HasWorkflowAsync(RepositoryName repository, CancellationToken cancellationToken) =>
            Task.FromResult<bool?>(sandbox.Unavailable ? null : sandbox.Main.ContainsKey(SandboxWorkflow.Path));

        public Task<IReadOnlyList<ServedPartnerMock>?> ServedAsync(IReadOnlyCollection<PartnerMockName> names, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ServedPartnerMock>?>(sandbox.Served?.Where(served => names.Contains(served.Name)).ToList());

        public Task<VisibilityDecisions> VisibilityOfAsync(ApiName api, CancellationToken cancellationToken) => visibilities.ReadAsync(api, cancellationToken);
    }

    /// <summary>The names the folders of the teams hold: those the test gives.</summary>
    private sealed class NamesOfFiles(TeamsKnown teams) : ITeamNameFilesGateway
    {
        public ValueTask<KnownTeamNames?> ReadAsync(CancellationToken cancellationToken) => teams.KnownAsync(cancellationToken);
    }

    /// <summary>The texts of the contracts kept, and how many times one was read.</summary>
    private sealed class CountedTexts(FileApiOperationsStore operations) : IKeptContractTextsGateway
    {
        internal int Reads { get; set; }

        public Task<string?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken)
        {
            Reads++;
            return operations.TextOfAsync(api, cancellationToken);
        }

        public Task<string?> UndescribedOfAsync(ApiIdentity api, CancellationToken cancellationToken) => operations.UndescribedOfAsync(api, cancellationToken);

        public Task<string> RevisionAsync(CancellationToken cancellationToken) => operations.RevisionAsync(cancellationToken);
    }

    /// <summary>The journal of the decisions, whose file may no longer be readable for a while.</summary>
    private sealed class UnreadableJournal(FilePartnerDecisionJournal journal) : IPartnerDecisionJournalGateway
    {
        internal bool Unreadable { get; set; }

        public Task<PartnerDecisions> ReadAsync(CancellationToken cancellationToken) => Unreadable ? throw new IOException("journal") : journal.ReadAsync(cancellationToken);

        public Task<PartnerMaskDecisions> ReadMasksAsync(CancellationToken cancellationToken) => Unreadable ? throw new IOException("journal") : journal.ReadMasksAsync(cancellationToken);

        public Task RecordAsync(PartnerDecisionId id, PartnerDecision decision, CancellationToken cancellationToken) => journal.RecordAsync(id, decision, cancellationToken);

        public Task RecordAsync(PartnerDecisionId id, PartnerDecision decision, Func<PartnerDecisions, bool> admitted, CancellationToken cancellationToken) =>
            journal.RecordAsync(id, decision, admitted, cancellationToken);

        public Task RecordAsync(PartnerDecisionId id, PartnerMaskDecision decision, CancellationToken cancellationToken) => journal.RecordAsync(id, decision, cancellationToken);
    }
}
