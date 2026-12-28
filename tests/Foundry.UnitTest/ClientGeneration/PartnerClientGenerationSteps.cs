// Bindings of partner-client-generation.feature: the plan of the typed client of a person of a partner company (EP-006-S10, FR-601, FR-607,
// FR-401), at the use-case level. The catalogue, the operations and the text of the contract, the journals, the views and the
// mocks of the company are the real file adapters, in a temporary directory, written by the real use cases of the pass;
// ReadPartnerClientContractUseCase answers the double of the instance as its endpoint does, and PlanApiClientUseCase plans.
// Kiota, the command line, Keycloak and Microcks are proven by Foundry.IntegrationTest (Containers/PartnerClientGenerationTest).
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.PartnerChanges;
using Microsoft.Extensions.Configuration;
using Reqnroll;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.ClientGeneration;

[Binding]
[Scope(Tag = "partner-client-generation")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class PartnerClientGenerationSteps : IDisposable
{
    private const string Team = "payments-team";
    private const string Platform = "payments-platform";
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly OperationKey PaymentsGet = new("GET /payments/{paymentId}");
    private static readonly OperationKey MethodsDelete = new("DELETE /methods/{methodId}");
    private static readonly OperationKey RefundsCreate = new("POST /payments/{paymentId}/refunds");

    private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-partner-client-");
    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("lumen-checkout-");
    private readonly PassTime clock = new() { Now = new DateTimeOffset(2026, 12, 9, 14, 0, 0, TimeSpan.Zero) };
    private readonly List<RepositoryName> repositories = [new RepositoryName(Forge.GitHub, "acme/" + Platform)];
    private readonly TeamsKnown teams;
    private readonly PartnersOf companies = new(LumenBank);
    private readonly PartnerClientContractSources sources;
    private readonly FileApiOperationsStore operations;
    private readonly FileCatalogueStore catalogue;
    private readonly FilePartnerDecisionJournal journal;
    private readonly FileVisibilityJournal visibilities;
    private Uri? mocks = new("https://microcks.acme.test");
    private string contract = string.Empty;
    private PartnerApiPageViewModel? page;
    private PartnerOpeningsViewModel? openings;
    private ApiClientPlanViewModel? plan;
    private Exception? refusal;

    public PartnerClientGenerationSteps()
    {
        teams = new(Team) { Repositories = repositories };
        operations = new FileApiOperationsStore(decisions.FullName);
        catalogue = new FileCatalogueStore(decisions.FullName);
        journal = new FilePartnerDecisionJournal(decisions.FullName);
        visibilities = new FileVisibilityJournal(decisions.FullName);
        sources = new PartnerClientContractSources(
            new FilePartnerCatalogueStore(decisions.FullName), new FilePartnerMockStore(decisions.FullName), journal, visibilities, new FileSandboxRepositoryJournal(decisions.FullName));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private VisibleKeptCatalogue Kept => new(catalogue, visibilities);

    public void Dispose()
    {
        decisions.Delete(recursive: true);
        repository.Delete(recursive: true);
    }

    [Given(@"^payments-team tient acme-payments 2\.3\.0 dans payments-platform, sous la licence « ([^»]+) »$")]
    public async Task TheTeamHoldsTheApi(string license)
    {
        var text = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "ClientGeneration", "reference", "acme-payments-partners-2.3.0.yaml"), Token);
        Assert.All([Team, Platform, "internalRiskScore", license], held => Assert.Contains(held, text, StringComparison.Ordinal));
        contract = text;
        await KeepAsync();
        await catalogue.WriteAsync(InternalCatalogue.Of(
            [new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(Team)]), new ImportDate(null)))], clock.Now), Token);
        await new FileSandboxRepositoryJournal(decisions.FullName).RecordAsync(new SandboxDeclarationId(Guid.NewGuid()),
            new SandboxRepository(new RepositoryName(Forge.GitHub, "acme-org/sandbox"), new PartnerDecisionTrace(new PartnerDecider("Thomas"), clock.Now)), Token);
    }

    [Given(@"^le contrat d'acme-payments n'a pas de licence, et la passe est repassée$")]
    public Task NoLicense() => PublishAsync("  license:\n    name: Conditions partenaires Acme\n    url: https://acme.example/conditions-partenaires\n", string.Empty);

    [Given(@"^la licence du contrat est « ([^»]+) », et la passe est repassée$")]
    public Task TheLicenseIs(string license) => PublishAsync("name: Conditions partenaires Acme", "name: " + license);

    [Given(@"^l'adresse de la licence est « ([^»]+) », et la passe est repassée$")]
    public Task TheLicenseIsAt(string address) => PublishAsync("url: https://acme.example/conditions-partenaires", $"url: \"{address}\"");

    [Given(@"^les noms des équipes ne se lisent plus, et la passe est repassée$")]
    public async Task TheTeamsAreUnreadable()
    {
        teams.Unreadable = true;
        await PassAsync();
    }

    [Given(@"^payments-team masque aux partenaires le champ internalRiskScore de payments\.get et l'opération methods\.delete$")]
    public async Task TheTeamMasks()
    {
        await MaskAsync(new MaskedField(PaymentsGet, new FieldSpot(MaskableField.PlaceOf("200"), "internalRiskScore")));
        await MaskAsync(new MaskedOperation(MethodsDelete));
    }

    [When(@"^payments-team rend internalRiskScore aux partenaires, et la passe est repassée$")]
    public async Task TheTeamUnmasks()
    {
        await MaskAsync(new MaskedField(PaymentsGet, new FieldSpot(MaskableField.PlaceOf("200"), "internalRiskScore")), PartnerMaskKind.Lifting);
        await PassAsync();
    }

    [When(@"^payments-team masque l'opération payments\.get aux partenaires, et la passe est repassée$")]
    public async Task TheTeamMasksPaymentsGet()
    {
        await MaskAsync(new MaskedOperation(PaymentsGet));
        await PassAsync();
    }

    [Given(@"^le dépôt « ([^»]+) » est rattaché à payments-team$")]
    public void TheRepositoryIsAttached(string repository) => repositories.Add(new RepositoryName(Forge.GitHub, repository));

    [Given(@"^le contrat d'acme-payments nomme « ([^»]+) » la réponse de (payments\.get|refunds\.create), et la passe est repassée$")]
    public async Task TheAnswerIsNamed(string type, string operation)
    {
        var former = operation == "payments.get" ? "Payment" : "Refund";
        contract = contract.Replace($"schemas/{former}\"", $"schemas/{type}\"", StringComparison.Ordinal);
        await PublishAsync($"\n    {former}:\n", $"\n    {type}:\n");
    }

    [Given(@"^acme-payments est ouverte à Lumen Bank, et la passe a écrit le document de Lumen Bank$")]
    public async Task TheApiIsOpen()
    {
        if (!(await journal.ReadAsync(Token)).IsOpen(new PartnerOpening(Payments.Name, LumenBank.Id)))
        {
            await DecideAsync(PartnerDecisionKind.Opening);
        }

        await PassAsync();
    }

    [Given(@"^payments-team vient de refermer acme-payments à Lumen Bank$")]
    public Task TheApiHasJustBeenClosed() => DecideAsync(PartnerDecisionKind.Closing);

    [Given(@"^payments-team a refermé acme-payments à Lumen Bank et la passe est repassée$")]
    public async Task TheApiIsClosed()
    {
        await DecideAsync(PartnerDecisionKind.Closing);
        await PassAsync();
    }

    [Given(@"^payments-team a rendu acme-payments privée et la passe est repassée$")]
    public async Task TheApiIsPrivate()
    {
        await TheApiHasJustBeenMadePrivate();
        await PassAsync();
    }

    [Given(@"^payments-team vient de rendre acme-payments privée$")]
    public Task TheApiHasJustBeenMadePrivate() => visibilities.RecordAsync(Payments.Name, new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId(Team)), clock.Now)), Token);

    [Given(@"^le journal des visibilités ne se lit plus$")]
    public void TheVisibilitiesAreUnreadable() => File.CreateSymbolicLink(StatePath("visibilities.jsonl"), StatePath("elsewhere.jsonl")).Refresh();

    [Given(@"^aucune passe n'a encore écrit le document de Lumen Bank$")]
    public void NoPassWroteTheDocument() => File.Delete(StatePath("partners", "lumen-bank.json"));

    [Given(@"^payments-team vient de masquer refunds\.create, et la passe n'est pas repassée$")]
    public Task AMaskSinceThePass() => MaskAsync(new MaskedOperation(RefundsCreate));

    [Given(@"^aucun dépôt bac à sable n'est déclaré$")]
    public void NoSandboxIsDeclared()
    {
        File.Delete(StatePath("sandbox-repository.jsonl"));
        NoContractIsWritten();
    }

    [Given(@"^le contrat ouvert à Lumen Bank n'a pas encore été écrit$")]
    public void NoContractIsWritten() => File.Delete(StatePath("partner-mocks", "lumen-bank.json"));

    [Given(@"^le contrat ouvert à Lumen Bank n'est pas écrit et la déclaration du dépôt bac à sable ne se lit plus$")]
    public async Task TheSandboxIsUnreadable()
    {
        NoContractIsWritten();
        await File.WriteAllTextAsync(StatePath("sandbox-repository.jsonl"), "{}\n", Token);
    }

    [Given(@"^payments-team masque toutes les opérations d'acme-payments$")]
    public async Task EveryOperationIsMasked()
    {
        await MaskAsync(new MaskedOperation(PaymentsGet));
        await MaskAsync(new MaskedOperation(RefundsCreate));
        await PassAsync();
    }

    [Given(@"^l'adresse des mocks pour les partenaires est réglée à « ([^»]+) »$")]
    public void ThePartnersReachTheMocksAt(string address) =>
        mocks = PartnerMockSettings.AddressOf(Settings(("foundry.microcks.partners-url", address), ("foundry.microcks.url", "http://microcks:8080")));

    [Given(@"^l'adresse des mocks n'est réglée que pour le portail, à « ([^»]+) »$")]
    public void OnlyThePortalReachesTheMocksAt(string address) =>
        mocks = PartnerMockSettings.AddressOf(Settings(("foundry.microcks.console-url", address), ("foundry.microcks.url", "http://microcks:8080")));

    [Given(@"^l'adresse des mocks n'est pas réglée$")]
    public void NoAddressOfTheMocks() => mocks = PartnerMockSettings.AddressOf(Settings());

    [Given(@"^l'adresse des mocks n'est réglée que pour Foundry, à « ([^»]+) »$")]
    public void OnlyFoundryReachesTheMocksAt(string address) => mocks = PartnerMockSettings.AddressOf(Settings(("foundry.microcks.url", address)));

    [Given(@"^le verrou de Léa désigne « ([^»]+) » avec le filtre « ([^»]+) »$")]
    public async Task TheLockNames(string location, string filter)
    {
        var folder = Directory.CreateDirectory(Path.Combine(repository.FullName, "src", "Generated", "AcmePayments"));
        await File.WriteAllTextAsync(Path.Combine(folder.FullName, "kiota-lock.json"), new JsonObject
        {
            ["descriptionLocation"] = location,
            ["lockFileVersion"] = "1.0.0",
            ["kiotaVersion"] = new PinnedKiota().Generator().Version.Value,
            ["clientClassName"] = "AcmePaymentsClient",
            ["clientNamespaceName"] = "AcmePayments",
            ["language"] = "CSharp",
            ["includePatterns"] = new JsonArray(filter),
            ["excludePatterns"] = new JsonArray(),
        }.ToJsonString(), Token);
    }

    [When(@"^Léa prépare le client « ([^»]+) » avec les opérations « ([^»]+) »$")]
    public Task LeaPlans(string api, string asked) => PlanAsync(new PlanApiClientQuery(new ApiName(api), "csharp") { Operations = [asked] });

    [When(@"^Léa prépare de nouveau le client « ([^»]+) »$")]
    public Task LeaPlansAgain(string api) => PlanAsync(new PlanApiClientQuery(new ApiName(api), "csharp"));

    [When(@"^Léa met à jour le client « ([^»]+) »$")]
    public Task LeaUpdates(string api) => PlanAsync(new PlanApiClientQuery(new ApiName(api), "csharp") { Update = true });

    [When(@"^Karim, de checkout-team, demande le contrat partenaire d'acme-payments$")]
    public async Task KarimAsks() =>
        refusal = await Record.ExceptionAsync(() => Reading(SignedInUser.MemberOf("checkout-team")).HandleAsync(new ReadPartnerClientContractQuery(Payments.Name), Token));

    [When(@"^l'adresse des mocks pour les partenaires est lue avec « ([^»]+) »$")]
    public void TheAddressIsRead(string address) => refusal = Record.Exception(() => ThePartnersReachTheMocksAt(address));

    [Then(@"^le démarrage s'arrête en nommant « ([^»]+) » sans répéter l'adresse$")]
    public void TheStartStops(string setting)
    {
        var stopped = Refused<InvalidOperationException>();
        Assert.StartsWith(setting, stopped.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("sandbox.acme.example", stopped.Message, StringComparison.Ordinal);
    }

    [When(@"^Léa ouvre la page d'acme-payments$")]
    public async Task LeaOpensThePage() => page = await new ReadPartnerApiUseCase(sources, PartnerUser.Of("lumen-bank")).HandleAsync(new ReadPartnerApiQuery("acme-payments"), Token);

    [Then(@"^la page donne la licence « ([^»]+) » et son adresse « ([^»]+) »$")]
    public void ThePageGivesTheLicense(string name, string address) => Assert.Equal(new CatalogueLicense(name, address), page!.License);

    [Then(@"^la page donne la licence « ([^»]+) » sans adresse$")]
    public void ThePageGivesTheNameAlone(string name) => Assert.Equal(new CatalogueLicense(name, null), page!.License);

    [Then(@"^la page ne donne aucune licence$")]
    public void ThePageGivesNoLicense()
    {
        Assert.Null(page!.License);
        Assert.NotEmpty(page.Operations);
    }

    [When(@"^Inès, administratrice de payments-team, lit les partenaires d'acme-payments$")]
    public async Task InesReadsThePartners() =>
        openings = await new ReadPartnerOpeningsUseCase(Kept, PartnerContentOf.Of(operations), companies, journal, SignedInUser.ManagerOf(Team))
            .HandleAsync(new ReadPartnerOpeningsQuery(Payments.Name), Token);

    [Then(@"^elle lit que (\d+) textes nomment ce qui est masqué$")]
    public void TextsAreWithheld(int withheld) => Assert.Equal(withheld, openings!.Withheld);

    [Then(@"^Kiota reçoit acme-payments 2\.3\.0 et ne génère que « ([^»]+) »$")]
    public void KiotaReceives(string filter)
    {
        Assert.Equal(Payments, Plan().Api);
        Assert.Equal([filter], Plan().IncludePaths);
        Assert.Empty(Plan().ExcludePaths);
        // Kiota takes a text that starts with a brace for JSON, and this one is YAML.
        Assert.StartsWith("\"openapi\": ", Plan().Contract, StringComparison.Ordinal);
    }

    [Then(@"^Kiota lit le contrat dans « ([^»]+) »$")]
    public void KiotaReadsTheContractAt(string file) => Assert.Equal(file, Plan().ContractFile);

    [Then(@"^la réponse de payments\.get a les champs « ([^»]+) »$")]
    public async Task TheResponseHolds(string fields)
    {
        var described = await new PublishedContractTexts(null!, new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance).OperationsAsync(Plan().Contract, Token);
        Assert.Equal(fields.Split(", "), described!.Answers.Single(answer => (answer.Operation, answer.Status) == (PaymentsGet.Value, "200")).Fields);
    }

    [Then(@"^refunds\.create reçoit un « ([^»]+) » et répond un « ([^»]+) »$")]
    public void TheRefundTypesAre(string request, string answer)
    {
        Assert.Equal(request, TypeAt(RefundsCreate, "requestBody"));
        Assert.Equal(answer, TypeAt(RefundsCreate, "responses", "201"));
    }

    [Then(@"^payments\.get répond un « ([^»]+) »$")]
    public void ThePaymentTypeIs(string answer) => Assert.Equal(answer, TypeAt(PaymentsGet, "responses", "200"));

    [Then(@"^rien de ce que Kiota reçoit ne contient « ([^»]+) », « ([^»]+) », « ([^»]+) » ni « ([^»]+) »$")]
    public void NothingInternalIsHandedToKiota(string field, string operation, string team, string platform) =>
        Assert.All([field, operation, team, platform, "acme.example", "x-foundry-examples"], hidden => Assert.DoesNotContain(hidden, Plan().Contract, StringComparison.OrdinalIgnoreCase));

    [Then(@"^la seule adresse du contrat est « ([^»]+) »$")]
    public void TheOnlyServerIs(string address)
    {
        Assert.Contains(address, Plan().Contract, StringComparison.Ordinal);
        Assert.Equal(1, Plan().Contract.Split("url").Length - 1);
    }

    [Then(@"^la préparation est refusée car le contrat n'a pas « ([^»]+) », et rien n'est confié à Kiota$")]
    public void RefusedNamingTheOperation(string operation) => Assert.Equal([operation], Refused<OperationsNotInContractException>().Operations);

    [Then(@"^la préparation est refusée car le catalogue n'a pas d'API « ([^»]+) », et rien n'est confié à Kiota$")]
    public void RefusedNamingTheApi(string api) => Assert.Equal(api, Refused<ApiNotInCatalogueException>().Api.Value);

    [Then(@"^la préparation est refusée car le contrat ouvert à Lumen Bank est en préparation, et rien n'est confié à Kiota$")]
    public void RefusedUntilWritten() => Refused<PartnerContractNotReadyException>();

    [Then(@"^la préparation est refusée car aucun contrat ouvert à Lumen Bank ne viendra, et rien n'est confié à Kiota$")]
    public void RefusedForGood() => Refused<PartnerContractUnavailableException>();

    [Then(@"^la préparation échoue faute de lire les visibilités, et rien n'est confié à Kiota$")]
    public void RefusedWithoutTheVisibilities() => Refused<IOException>();

    [Then(@"^la préparation est refusée car Foundry ne connaît aucune adresse de Microcks$")]
    public void RefusedWithoutMocks() => Refused<MockAddressUnknownException>();

    [Then(@"^la préparation est refusée car acme-payments ([0-9.]+) n'est plus servie, et rien n'est confié à Kiota$")]
    public void RefusedVersionNotServed(string version)
    {
        Assert.Equal(ApiIdentity.Of("acme-payments", version), Refused<LockedVersionNotServedException>().Api);
        refusal = null;
    }

    [Then(@"^la préparation est refusée car le contrat n'a plus « ([^»]+) », et rien n'est confié à Kiota$")]
    public void RefusedNamingTheLockedOperation(string filter) => Assert.Equal([filter], Refused<LockedOperationsNotInContractException>().Filters);

    [Then(@"^la demande est refusée car Karim n'est d'aucune entreprise partenaire$")]
    public void RefusedToAnInternalPerson() => Refused<NotAPartnerException>();

    /// <summary>The name of the component Kiota reads at this place of an operation.</summary>
    private string? TypeAt(OperationKey operation, params string[] place)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(Plan().Contract));
        var key = operation.Value.Split(' ');
        string[] path = ["paths", key[1], key[0].ToLowerInvariant(), .. place, "content", "application/json", "schema", "$ref"];
        return path.Aggregate(stream.Documents[0].RootNode, (node, name) => node[name]).ToString().Split('/')[^1];
    }

    private async Task PublishAsync(string written, string by)
    {
        Assert.Contains(written, contract, StringComparison.Ordinal);
        contract = contract.Replace(written, by, StringComparison.Ordinal);
        await KeepAsync();
        await PassAsync();
    }

    private async Task KeepAsync()
    {
        var described = await new PublishedContractTexts(null!, new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance).OperationsAsync(contract, Token);
        await operations.WriteAsync(Payments, described! with { Text = contract }, new OperationsTraffic(clock.Now, []), [], Token);
    }

    /// <summary>A file of the state the replicas share.</summary>
    private string StatePath(params string[] path) => Path.Combine([decisions.FullName, ".catalogue", .. path]);

    private T Refused<T>()
        where T : Exception
    {
        Assert.Null(plan);
        return Assert.IsType<T>(refusal);
    }

    private ApiClientPlanViewModel Plan() => plan ?? throw new InvalidOperationException("no plan: " + refusal);

    private ReadPartnerClientContractUseCase Reading(IUserAuthorization person) => new(sources, new YamlMockServedContracts(), mocks, person);

    private async Task PlanAsync(PlanApiClientQuery query)
    {
        try
        {
            plan = await new PlanApiClientUseCase(new PinnedKiota(), new InstalledKiota(), new PartnerInstance(Reading(PartnerUser.Of("lumen-bank"))), new KiotaLockFiles(repository.FullName), new GoModFile(repository.FullName))
                .HandleAsync(query, Token);
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusal = refused;
        }
    }

    private async Task DecideAsync(PartnerDecisionKind kind)
    {
        clock.Now = clock.Now.AddMinutes(1);
        await new DecidePartnerOpeningUseCase(Kept, companies, journal, clock, SignedInUser.ManagerOf(Team)).HandleAsync(new DecidePartnerOpeningCommand(
            new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Payments.Name, LumenBank.Id), kind), new PartnerDecider("Inès")), Token);
    }

    private async Task MaskAsync(MaskedPart part, PartnerMaskKind kind = PartnerMaskKind.Masking)
    {
        clock.Now = clock.Now.AddMinutes(1);
        await new DecidePartnerMaskUseCase(Kept, operations, journal, clock, SignedInUser.ManagerOf(Team))
            .HandleAsync(new DecidePartnerMaskCommand(new PartnerDecisionId(Guid.NewGuid()), Payments.Name, part, kind, new PartnerDecider("Inès")), Token);
    }

    /// <summary>The pass of the host: the views of the companies, then their mocks.</summary>
    private async Task PassAsync()
    {
        var content = PartnerContentOf.Of(operations, teams: teams);
        await new ProjectPartnerCataloguesUseCase(Kept, content, journal, companies, new FilePartnerCatalogueStore(decisions.FullName))
            .HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token);
        await new ProjectPartnerMocksUseCase(Kept, new PartnerMockProjectionSources(content, operations, new FileSandboxRepositoryJournal(decisions.FullName), new YamlPartnerMockContracts()),
            journal, companies, new FilePartnerMockStore(decisions.FullName)).HandleAsync(new ProjectPartnerMocksCommand(PassId.New()), Token);
    }

    private static IConfiguration Settings(params (string Name, string Value)[] settings) =>
        new ConfigurationBuilder().AddInMemoryCollection(settings.ToDictionary(setting => setting.Name.Replace('.', ':'), setting => (string?)setting.Value)).Build();

    private sealed class InstalledKiota : IInstalledClientGeneratorGateway
    {
        public Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken) => Task.FromResult<GeneratorVersion?>(new PinnedKiota().Generator().Version);
    }

    /// <summary>The Foundry instance, answering a person of Lumen Bank as its endpoint does, none for a version it does not serve.</summary>
    private sealed class PartnerInstance(ReadPartnerClientContractUseCase read) : IClientContractsGateway
    {
        public Task<OfferedLanguages> OfferedAsync(CancellationToken cancellationToken) => Task.FromResult(OfferedLanguages.All);

        public async Task<ServedClientContract?> ServedAsync(ApiName api, ApiVersion? version, CancellationToken cancellationToken)
        {
            try
            {
                var served = await read.HandleAsync(new ReadPartnerClientContractQuery(api) { Version = version }, cancellationToken);
                return new ServedClientContract(served.Api, served.Content, PortalClientContracts.OperationsOf(new ContractOperationsDescriptions(new YamlContractDescriptions()), served.Content));
            }
            catch (ContractVersionNotServedException)
            {
                return null;
            }
        }
    }
}
