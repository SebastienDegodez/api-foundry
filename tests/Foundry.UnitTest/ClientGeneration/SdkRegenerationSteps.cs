using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.DomainEvents;
using Foundry.Infrastructure.Forges;
using Foundry.SharedKernel.Events;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.MigrationGuides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Reqnroll;

// Bindings of sdk-regeneration.feature: the CI of an SDK repository told of a new contract in force, the contract it then reads
// and the code it generates again (EP-007), at the use-case level. FollowSdkContractsUseCase reads the catalogue kept (in memory)
// through its published ContractsInForce, finds the commit of the contract with the real ForgeSdkContractOrigins on a git held in
// memory, journals it in the real FileSdkContractImports of a folder of its own and publishes it with the real in-process
// publisher, whose handler asks the forge, the same double, to start the CI. The CI is its run, as a verified token gives it; the
// command line, the real PlanSdkRegenerationUseCase and SdkCheckoutFolder on a repository written by the initialisation, Kiota a
// double. The token itself, GitHub, the routes and the workflow are Foundry.IntegrationTest.

namespace Foundry.UnitTest.ClientGeneration;

[Binding]
[Scope(Tag = "sdk-regeneration")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class SdkRegenerationSteps : IDisposable
{
    private const string Sdk = "payments-team/acme-payments-sdk-dotnet";
    private const string ContractRepository = "payments-team/acme-payments-api";
    private const string ContractPath = "openapi/acme-payments.yaml";
    private const string Csproj = "src/AcmePayments.Client/AcmePayments.Client.csproj";
    private const string Changelog = "CHANGELOG.md";
    private const string Extensions = "src/AcmePayments.Client/Custom/RefundsExtensions.cs";

    private static readonly DateTimeOffset PassedAt = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);
    private static readonly Uri Mocks = new("http://microcks.acme.internal:8080");
    private static readonly PipelineRun Ci = new("812734", new PipelineTrigger("refs/heads/main", "repository_dispatch"));
    private static readonly ApiName AcmePayments = new("acme-payments");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-sdk-regeneration-").FullName;
    private readonly Kept catalogue = new();
    private readonly KeptReviews reviews = new();
    private readonly GitForge forge = new();
    private readonly States states = new();
    private PipelineRun? running;
    private readonly ImportedApis apis = new();
    private readonly List<ApiClientPlanViewModel> kiota = [];
    private readonly ServiceProvider services;
    private readonly ManualTime clock = new(PassedAt);
    private readonly List<string> told = [];
    private readonly SdkContractSearches searches;
    private Exception? refusal;
    private bool stopsOnceJournaled;
    private SdkContractViewModel? described;
    private byte[]? received;
    private SdkRegenerationPlanViewModel? plan;
    private Dictionary<string, string> before = [];

    public SdkRegenerationSteps()
    {
        searches = new SdkContractSearches(clock, told.Add);
        services = new ServiceCollection()
            .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
            .AddDomainEventsModule()
            .AddScoped<IDomainEventHandler<SdkContractImported>>(_ => new RequestSdkRegenerationHandler(Repositories, states, Regenerations))
            .BuildServiceProvider();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private FileSdkRepositories Repositories => new(folder);

    private FileSdkContractImports Journal => new(folder, TimeProvider.System);

    private Dictionary<Forge, ISdkContractForge> Forges => new() { [Forge.GitHub] = forge };

    private ForgeSdkRegenerations Regenerations => new(Forges);

    private SdkRepositoriesNotRevoked Identities => new(new ForgeSdkRepositoryIdentities(Repositories, Forges), Repositories, new AccessSdkPipelineRevocations(new RevokedSdkPipelines(Trust)));

    private PipelineTrustJournal Trust => new(new FilePipelineTrustLines(folder));

    private ForgeSdkContractOrigins Origins => new(Forges, apis, new ContractIdentities(new YamlContractShapes()));

    private CatalogueSdkContractsInForce InForce => new(new ContractsInForce(catalogue, reviews, Mocks));

    private string Clone => Path.Combine(folder, "clone");

    public void Dispose()
    {
        services.Dispose();
        Directory.Delete(folder, recursive: true);
    }

    [Given(@"^l'API acme-payments en version 2\.3\.0, propriété de payments-team, importée de payments-team/acme-payments-api$")]
    public void AcmePaymentsImported() => Merge("2.3.0", "2.3.0");

    [Given(@"^payments-team/acme-payments-sdk-dotnet donné comme dépôt SDK \.NET d'acme-payments, autonome sur le contrat 2\.3\.0$")]
    public Task TheSdkRepository() => Repositories.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(Target("acme-payments"), new RepositoryName(Forge.GitHub, Sdk)), Token);

    [Given(@"^Foundry a déjà suivi le contrat 2\.3\.0$")]
    public async Task AlreadyFollowed()
    {
        await ImportAsync("2.3.0");
        Assert.Null(refusal);
        forge.Started.Clear();
    }

    [Given(@"^le contrat ([\d.]+) mergé dans payments-team/acme-payments-api au commit (\w+)$")]
    public void Merged(string version, string commit) => Merge(version, commit);

    [Given(@"^le contrat 2\.4\.0 seulement proposé par une PR et servi par le mock$")]
    public void OnlyProposed()
    {
        Merge("2.4.0", "3f9c2a1");
        Keep("2.4.0", Proposal("2.4.0"));
    }

    [Given(@"^GitHub refuse les déclenchements$")]
    public void TheForgeRefuses() => forge.Refusing = true;

    [Given(@"^payments-team/acme-payments-api ne répond pas$")]
    public void TheContractRepositoryIsSilent() => forge.Silent = true;

    [Given(@"^le dépôt SDK est (.+)$")]
    public void TheSdkRepositoryIs(string state) => states.State = state switch
    {
        "à initialiser" => SdkRepositoryState.ToInitialize,
        "en cours d'initialisation" => SdkRepositoryState.Initializing(new Uri("https://github.com/" + Sdk + "/pull/1")),
        "déjà autonome sur le contrat 2.4.0" => SdkRepositoryState.Autonomous(new ApiVersion("2.4.0")),
        _ => SdkRepositoryState.Unknown,
    };

    [Given(@"^Foundry a suivi le contrat ([\d.]+) de payments-team/acme-payments-api au commit (\w+)$")]
    public async Task Followed(string version, string commit)
    {
        Merge(version, commit);
        await ImportAsync(version);
    }

    [Given(@"^Foundry importe acme-payments ([\d.]+)$")]
    [When(@"^Foundry importe acme-payments ([\d.]+)$")]
    public async Task ImportAsync(string version)
    {
        Keep(version);
        await PassAsync();
    }

    [When(@"^Foundry relit les APIs importées$")]
    public async Task PassAsync()
    {
        await using var scope = services.CreateAsyncScope();
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(Token);
        var follow = new FollowSdkContractsUseCase(
            Repositories, new SdkContractSourcesOfAPass(InForce, Origins, Identities, searches), new StoppingJournal(Journal, stopsOnceJournaled ? stopping : null), scope.ServiceProvider.GetRequiredService<IDomainEventPublisher>());
        refusal = await Record.ExceptionAsync(() => follow.HandleAsync(new FollowSdkContractsCommand(PassId.New()), stopping.Token));
    }

    [When(@"^6 heures passent et Foundry relit les APIs importées$")]
    public Task SixHoursLater()
    {
        clock.Now += TimeSpan.FromHours(6);
        return PassAsync();
    }

    [Given(@"^payments-team/acme-payments-sdk-dotnet est supprimé, puis recréé sous le même nom$")]
    public void TheSdkRepositoryIsAnother() => forge.SdkId = "990001";

    [Given(@"^Inès a révoqué le pipeline de payments-team/acme-payments-sdk-dotnet pour acme-payments$")]
    public Task RevokedPipeline() => Trust.RecordAsync(new RoleDecisionId(Guid.NewGuid()), held => held.With([new SdkPipeline(SdkAccess, null)]).Revoke(SdkAccess, ByInes), Token);

    [Given(@"^Inès a autorisé de nouveau le pipeline de payments-team/acme-payments-sdk-dotnet pour acme-payments$")]
    public Task AuthorisedPipeline() => Trust.RecordAsync(
        new RoleDecisionId(Guid.NewGuid()), held => held.Authorise(SdkAccess, new PipelineGrant(new ForgeRepositoryId(forge.SdkId, "7"), new TeamSpaceId("payments-team")), ByInes), Token);

    private static PipelineAccess SdkAccess => new(new ApiName("acme-payments"), new RepositoryName(Forge.GitHub, Sdk));

    private RoleTrace ByInes => new("Inès", clock.Now);

    [Given(@"^Foundry s'arrête dès qu'il a noté une version$")]
    public void ItStopsOnceJournaled() => stopsOnceJournaled = true;

    [When(@"^la CI du nouveau dépôt demande la dernière version importée d'acme-payments$")]
    public Task TheOtherRepositoryAsks() => AsksAsync(Ci with { RepositoryId = "990001" }, "acme-payments");

    [Then(@"^Foundry signale que payments-team/acme-payments-sdk-dotnet n'est plus le dépôt qu'il connaissait$")]
    public void ToldAsReplaced()
    {
        var replaced = Assert.IsType<SdkRepositoryReplacedException>(Assert.Single(Assert.IsType<AggregateException>(refusal).InnerExceptions));
        Assert.Equal((Sdk, "990001", "SdkRepositoryReplaced: " + Sdk), (replaced.Repository.Value, replaced.Now.Id, replaced.Message));
    }

    [Then(@"^Foundry a signalé une fois qu'acme-payments 2\.4\.0 n'est pas suivie$")]
    public void ToldOnce()
    {
        Assert.Null(refusal);
        Assert.Contains("acme-payments: version 2.4.0", Assert.Single(told), StringComparison.Ordinal);
    }

    [Then(@"^Foundry n'a cherché son commit qu'une fois$")]
    public void LookedForOnce() => Assert.Equal(1, forge.Listed - 1); // the first one was that of 2.3.0

    [When(@"^un partenaire de globex demande la dernière version importée d'acme-payments$")]
    public async Task APartnerAsks() =>
        refusal = await Record.ExceptionAsync(async () => described = await DescribeAsync(PartnerUser.Of("globex"), new ReadSdkContractQuery(Target("acme-payments"), null)));

    [Then(@"^Foundry refuse : le contrat d'un SDK n'est pas lu par une entreprise partenaire$")]
    public void RefusedToAPartner() => Assert.IsType<NotAnInternalUserException>(refusal);

    [When(@"^payments-team/acme-payments-api répond de nouveau et Foundry relit les APIs importées$")]
    public async Task TheContractRepositoryAnswers()
    {
        Assert.IsType<SdkRepositoryForgeUnavailableException>(Assert.Single(Assert.IsType<AggregateException>(refusal).InnerExceptions));
        forge.Silent = false;
        await PassAsync();
    }

    [When(@"^la CI du dépôt SDK, sur sa branche par défaut, demande le contrat de ([\w/.-]+) au commit (?:de la version )?([\w.]+)$")]
    public Task TheCiAsksForTheContract(string repository, string commit) => AsksForTheContractAsync(Ci, repository, commit);

    [When(@"^la CI d'un fork du dépôt SDK demande le contrat de ([\w/.-]+) au commit (\w+)$")]
    public Task AForkAsksForTheContract(string repository, string commit) => AsksForTheContractAsync(Ci with { RepositoryId = "990001" }, repository, commit);

    [Then(@"^elle ne reçoit aucun octet du contrat$")]
    public void NothingReceived() => Assert.Null(received);

    private async Task AsksForTheContractAsync(PipelineRun run, string repository, string commit)
    {
        running = run;
        refusal = await Record.ExceptionAsync(async () => received = await FileAsync(new ContractReference(new RepositoryName(Forge.GitHub, repository), Commit(commit))));
        asked = commit;
    }

    [When(@"^la CI d'un fork du dépôt SDK demande la dernière version importée d'acme-payments$")]
    public Task AForkAsks() => AsksAsync(Ci with { RepositoryId = "990001" }, "acme-payments");

    [When(@"^la CI du dépôt SDK, (sur une autre branche|sur un tag du nom de la branche par défaut|pour une pull request|pour une pull request vers sa branche par défaut|pour un commentaire) demande la dernière version importée d'acme-payments$")]
    public Task AnotherRunAsks(string run) => AsksAsync(Ci with
    {
        Trigger = run switch
        {
            "sur une autre branche" => new PipelineTrigger("refs/heads/feature", "push"),
            "sur un tag du nom de la branche par défaut" => new PipelineTrigger("refs/tags/main", "push"),
            "pour une pull request" => new PipelineTrigger("refs/pull/7/merge", "pull_request"),
            "pour un commentaire" => new PipelineTrigger("refs/heads/main", "issue_comment"),
            _ => new PipelineTrigger("refs/heads/main", "pull_request_target"),
        },
    }, "acme-payments");

    [When(@"^la CI du dépôt SDK, sur sa branche par défaut, demande la dernière version importée d'([\w-]+)$")]
    public Task TheCiAsksFor(string api) => AsksAsync(Ci, api);

    [When(@"^(?:Inès|Karim), membre de ([\w-]+), demande la dernière version importée d'acme-payments$")]
    public async Task APersonAsks(string team)
    {
        running = null;
        refusal = await Record.ExceptionAsync(async () => described = await DescribeAsync(SignedInUser.MemberOf(team), new ReadSdkContractQuery(Target("acme-payments"), running)));
    }

    [Given(@"^le dépôt SDK récupéré, avec le csproj modifié par Lucas et Custom/RefundsExtensions\.cs ajouté$")]
    public async Task TheCheckout()
    {
        var api = ApiIdentity.Of("acme-payments", "2.3.0");
        var project = SdkProject.Of(new SdkTarget(api.Name, ClientLanguage.CSharp));
        var contract = new SdkContract(api, new YamlMockServedContracts().PointedAt(TextOf("2.3.0"), MockAddress.Of(Mocks, api)));
        var projects = new KiotaSdkProjects(GenerateAsync, new PinnedKiota());
        var files = (await projects.GeneratedAsync(project, contract, Token)).And(projects.CreatedOnce(project, contract, Forge.GitHub));
        var repository = new SdkRepository(Target("acme-payments"), new RepositoryName(Forge.GitHub, Sdk));
        var manifest = SdkManifestJson.Of(new SdkInitialisationId(Guid.NewGuid()), new SdkInitialisation(repository, new SdkManifest(new SdkBuild(api, new PinnedKiota().Generator().Version), files)));
        foreach (var file in files.All.Append(new SdkFile(SdkManifestJson.Path, manifest)))
        {
            Write(file.Path, file.Content);
        }

        Write(Csproj, Read(Csproj).Replace("</Project>", "  <!-- Lucas -->\n</Project>", StringComparison.Ordinal));
        Write(Extensions, "namespace AcmePayments.Client.Custom;\n");
        Write(project.Generated + "/Models/Gone.cs", "// what the next contract no longer holds\n");
        before = Files();
        kiota.Clear();
    }

    [When(@"^la CI lance « foundry client generate acme-payments --project »$")]
    public async Task TheCiGenerates()
    {
        running = Ci;
        var copy = new SdkWorkingCopy(Clone);
        plan = await new PlanSdkRegenerationUseCase(new SdkCheckoutFolder(Clone), new FoundryInProcess(this), new InstalledKiota(), ClientGenerationModule.ReleasesOf(copy))
            .HandleAsync(new PlanSdkRegenerationQuery(AcmePayments), Token);
        await ClientGenerationModule.RegenerateAsync(plan, GenerateAsync, copy, "https://foundry.acme.internal/#changes/acme-payments", Token);
    }

    [Then(@"^Foundry déclenche une fois la CI de payments-team/acme-payments-sdk-dotnet pour acme-payments ([\d.]+) avec « (\S+) @ (\w+) »$")]
    public void StartedOnce(string version, string repository, string commit)
    {
        var (started, contract) = Assert.Single(forge.Started);
        Assert.Equal((Sdk, version, new ContractReference(new RepositoryName(Forge.GitHub, repository), Commit(commit))),
            (started.Repository.Value, contract.Version.Value, contract.Origin.Reference));
    }

    [Then(@"^Foundry n'a déclenché la CI de payments-team/acme-payments-sdk-dotnet qu'une fois$")]
    public void StartedNoMoreThanOnce() => Assert.Single(forge.Started);

    [Then(@"^Foundry ne déclenche aucune CI$")]
    public void NothingStarted() => Assert.Empty(forge.Started);

    [Then(@"^la dernière version importée d'acme-payments reste 2\.3\.0$")]
    public async Task TheLastVersionStays() => Assert.Equal("2.3.0", (await Journal.ReadAsync(Token)).LastOf(Target("acme-payments"))?.Version.Value);

    [Then(@"^l'import n'échoue pas$")]
    public void TheImportStands() => Assert.Null(refusal);

    [Then(@"^la CI du dépôt SDK, sur sa branche par défaut, lit que la dernière version importée est ([\d.]+), de (\S+) @ (\w+)$")]
    public async Task TheCiReads(string version, string repository, string commit)
    {
        await AsksAsync(Ci, "acme-payments");
        Assert.Equal(new SdkContractViewModel("acme-payments", version, repository, Commit(commit).Value, MockAddress.Of(Mocks, ApiIdentity.Of("acme-payments", version)).Value), described! with { Guides = [] });
    }

    [Then(@"^elle reçoit les octets du fichier de ce commit$")]
    public void ItReceivesTheBytes()
    {
        Assert.Null(refusal);
        Assert.Equal(forge.Files[Commit(asked!).Value], received);
    }

    [Then(@"^Foundry refuse : le contrat d'([\w-]+) est réservé à la CI de son dépôt SDK et à son équipe$")]
    public void RefusedAsReserved(string api) => Assert.Equal(new ApiName(api), Assert.IsType<SdkContractReservedException>(refusal).Api);

    [Then(@"^Foundry refuse : ce contrat d'acme-payments n'a pas été importé$")]
    public void RefusedAsNotImported()
    {
        Assert.Equal(AcmePayments, Assert.IsType<SdkContractNotImportedException>(refusal).Api);
        Assert.Null(received);
    }

    [Then(@"^elle lit que la dernière version importée est ([\d.]+)$")]
    public void SheReads(string version)
    {
        Assert.Null(refusal);
        Assert.Equal(version, described?.Version);
    }

    [Then(@"^Generated/ est ce que Kiota écrit depuis le contrat ([\d.]+), dont le seul serveur est le mock$")]
    public void GeneratedFromTheContract(string version)
    {
        var generation = Assert.Single(kiota);
        Assert.Equal((ApiIdentity.Of("acme-payments", version), "contract/acme-payments.yaml", "src/AcmePayments.Client/Generated"), (generation.Api, generation.ContractFile, generation.Folder));
        var server = Assert.Single(generation.Contract.Split('\n'), line => line.StartsWith("- url: ", StringComparison.Ordinal));
        Assert.Equal("- url: " + MockAddress.Of(Mocks, generation.Api).Value, server.TrimEnd('\r').Replace("\"", "", StringComparison.Ordinal));
        Assert.Equal(generation.Contract, Read("contract/acme-payments.yaml"));
        Assert.Contains(version, Read("src/AcmePayments.Client/Generated/AcmePaymentsClient.cs"), StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(Clone, "src/AcmePayments.Client/Generated/Models/Gone.cs")));
    }

    [Then(@"^le manifeste dit ([\d.]+), de (\S+) @ (\w+), et garde ses autres champs$")]
    public void TheManifestSays(string version, string repository, string commit)
    {
        using var held = JsonDocument.Parse(before[SdkManifestJson.Path]);
        using var written = JsonDocument.Parse(Read(SdkManifestJson.Path));
        Assert.Equal((version, repository, Commit(commit).Value),
            (written.RootElement.GetProperty("contract").GetString(), written.RootElement.GetProperty("source").GetProperty("repository").GetString(), written.RootElement.GetProperty("source").GetProperty("commit").GetString()));
        Assert.All(["api", "language", "generator", "initialisation", "files"], field => Assert.Equal(held.RootElement.GetProperty(field).GetRawText(), written.RootElement.GetProperty(field).GetRawText()));
    }

    [Then(@"^le projet garde ce que Lucas y a écrit et passe en version 1\.0\.1, que le CHANGELOG raconte$")]
    public void TheVersionIsRaised()
    {
        Assert.Equal(before[Csproj].Replace("<Version>1.0.0<", "<Version>1.0.1<", StringComparison.Ordinal), Read(Csproj));
        Assert.StartsWith("# Changelog\n\n## 1.0.1\n", Read(Changelog), StringComparison.Ordinal);
    }

    [Given(@"^la version 2\.4\.0 a retiré refundId puis status de la réponse de refunds\.create$")]
    public void TheVersionBreaks() => Keep("2.4.0", Proposal("2.4.0", Removed("refundId"), Removed("status")).MergedOn(PassedAt));

    [Given(@"^payments-team a publié le guide de migration du retrait de refundId, pas celui de status$")]
    public Task OneGuideIsPublished()
    {
        var guide = Foundry.Domain.Catalogue.MigrationGuides.ProposedFor(catalogue.Catalogue!.Comparisons, ApiExamples.None, [])[0];
        return reviews.RecordAsync(AcmePayments, new MigrationGuideReview(guide.Subject.Id,
            new GuideVerdict(new GuideReviewer(new TeamSpaceId("payments-team"), PassedAt), new PublishedGuide(new GuideExplanation("refundId devient id"), null))), Token);
    }

    [Then(@"^elle lit que seul le retrait de refundId a un guide publié$")]
    public void OneGuideIsRead()
    {
        Assert.Null(refusal);
        var guided = Assert.Single(described!.Guides);
        Assert.Equal(("POST /payments/{paymentId}/refunds", "201", "body.refundId", "property", string.Empty, "removed"),
            (guided.Operation, guided.Part, string.Join('.', guided.Location), guided.Kind, guided.Value, guided.Sign));
    }

    [Then(@"^rien d'autre n'a changé$")]
    public void NothingElseChanged() => Assert.Equal(TheTeams(before), TheTeams(Files()));

    [Then(@"^le SDK est déjà sur 2\.3\.0 et aucun fichier n'a changé$")]
    public void AlreadyThere()
    {
        Assert.Equal(("2.3.0", null), (plan!.Source.Version, plan.Contract));
        Assert.Empty(kiota);
        Assert.Equal(before, Files());
    }

    private string? asked;

    private static Dictionary<string, string> TheTeams(Dictionary<string, string> files) => files
        .Where(file => !file.Key.StartsWith("src/AcmePayments.Client/Generated/", StringComparison.Ordinal) && file.Key is not ("contract/acme-payments.yaml" or Csproj or Changelog or SdkManifestJson.Path))
        .ToDictionary();

    private async Task AsksAsync(PipelineRun run, string api)
    {
        running = run;
        described = null;
        refusal = await Record.ExceptionAsync(async () => described = await DescribeAsync(SignedInUser.MemberOf(), new ReadSdkContractQuery(Target(api), running)));
    }

    private Task<SdkContractViewModel> DescribeAsync(IUserAuthorization user, ReadSdkContractQuery query) =>
        new ReadSdkContractUseCase(Identities, user, new Owners(), Journal, InForce).HandleAsync(query, Token);

    private async Task<byte[]> FileAsync(ContractReference reference) =>
        (await new ReadSdkContractFileUseCase(Identities, SignedInUser.MemberOf(), new Owners(), Journal, Origins).HandleAsync(new ReadSdkContractFileQuery(Target("acme-payments"), running, reference), Token)).Content.ToArray();

    /// <summary>The commit whose short identifier or whose version this is.</summary>
    private static ContractCommit Commit(string text) => new(text.Replace(".", string.Empty, StringComparison.Ordinal).PadRight(40, '0'));

    private void Merge(string version, string commit) => forge.Merge(Commit(commit).Value, System.Text.Encoding.UTF8.GetBytes(TextOf(version)));

    private static string TextOf(string version) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ClientGeneration", "reference", "acme-payments-2.3.0.yaml")).Replace("version: \"2.3.0\"", $"version: \"{version}\"", StringComparison.Ordinal);

    private void Keep(string version, params VersionComparison[] proposals)
    {
        apis.Api = ApiIdentity.Of("acme-payments", version);
        catalogue.Catalogue = InternalCatalogue.Of(
            CatalogueEntries.Of([new CatalogueEntry(new ServedApi(apis.Api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(PassedAt)))], []),
            new CataloguePass(PassedAt, VersionComparisons.Of(proposals)));
    }

    private static OperationChange Removed(string field) => new(
        new ChangeSite(new ChangePlace(new MessagePart("201"), ["body", field]), new ChangeFacet(new ChangeKind("property"), new ChangeValue(string.Empty))),
        new ChangeJudgement(new ChangeSign("removed"), new ChangeVerdict("breaking")));

    private static VersionComparison Proposal(string proposed, params OperationChange[] changes) => new(
        new ComparisonSubject(AcmePayments, new ProposingPullRequest(
            new PullRequestKey(new RepositoryName(Forge.GitHub, ContractRepository), new PullRequestNumber(42)),
            new PullRequestHead(new Uri("https://github.com/payments-team/acme-payments-api/pull/42"), new CommitId("a1b2c3d")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion("2.3.0"), new ApiVersion(proposed)), new ComparisonPrint(new OperationsPrint("print-2.3.0"), new OperationsPrint("print-" + proposed))),
            new ComparisonFindings(ComparisonState.ProposedAt(PassedAt), ChangedOperations.Of(changes.Length == 0 ? [] : [new ChangedOperation(new OperationName(new OperationKey("POST /payments/{paymentId}/refunds"), null), new OperationChanges(changes))]))));

    private static SdkTarget Target(string api) => new(new ApiName(api), ClientLanguage.CSharp);

    private void Write(string path, string content)
    {
        var place = Path.Combine(Clone, path);
        Directory.CreateDirectory(Path.GetDirectoryName(place)!);
        File.WriteAllText(place, content);
    }

    private string Read(string path) => File.ReadAllText(Path.Combine(Clone, path));

    private Dictionary<string, string> Files() => Directory.EnumerateFiles(Clone, "*", SearchOption.AllDirectories)
        .ToDictionary(file => Path.GetRelativePath(Clone, file).Replace('\\', '/'), File.ReadAllText);

    /// <summary>Kiota, writing the client of the version it read, and its lock.</summary>
    private async Task GenerateAsync(ApiClientPlanViewModel generation, string repository, CancellationToken cancellationToken)
    {
        kiota.Add(generation);
        var generated = Directory.CreateDirectory(Path.Combine(repository, generation.Folder)).FullName;
        await File.WriteAllTextAsync(Path.Combine(generated, generation.ClassName + ".cs"), "// " + generation.Api.Version.Value + "\n", cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(generated, "kiota-lock.json"), "{}", cancellationToken);
    }

    private sealed class InstalledKiota : IInstalledClientGeneratorGateway
    {
        public Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken) => Task.FromResult<GeneratorVersion?>(new PinnedKiota().Generator().Version);
    }

    /// <summary>The team of acme-payments, the only API of this instance.</summary>
    private sealed class Owners : ISdkApiOwners
    {
        public Task<TeamSpaceId?> OwnerTeamOfAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
            Task.FromResult(api == AcmePayments ? teams.FirstOrDefault(team => team.Value == "payments-team") : null);
    }

    private sealed class Kept : IKeptCatalogueGateway
    {
        public InternalCatalogue? Catalogue { get; set; }

        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Catalogue);
    }

    private sealed class States : ISdkRepositoryStatesGateway
    {
        public SdkRepositoryState State { get; set; } = SdkRepositoryState.Autonomous(new ApiVersion("2.3.0"));

        public Task<SdkRepositoryState> StateOfAsync(SdkRepository repository, CancellationToken cancellationToken) => Task.FromResult(State);

        public Uri AddressOf(RepositoryName repository) => throw new NotSupportedException();
    }

    /// <summary>The API as Microcks imports it from its repository, bound to payments-team.</summary>
    private sealed class ImportedApis : IDesignOwnedApis
    {
        public ApiIdentity Api { get; set; } = ApiIdentity.Of("acme-payments", "2.3.0");

        public ValueTask<IReadOnlyList<PublishedOwnedApi>> ImportedAsync(CancellationToken cancellationToken)
        {
            var repository = new RepositoryName(Forge.GitHub, ContractRepository);
            return ValueTask.FromResult<IReadOnlyList<PublishedOwnedApi>>(
                [new PublishedOwnedApi(Api, ApiOwner.Of([new TeamSpaceId("payments-team")]), [], PublishedApiProtocol.Rest, PassedAt, [repository]) { ContractFiles = [new PublishedContractFile(repository, ContractPath, "main")] }]);
        }

        public ValueTask<IReadOnlyList<PublishedOwnedApi>> ServedAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    /// <summary>GitHub: the commits of the contract, the most recent first, and the CI it was asked to start; silent for the contracts, or refusing to start.</summary>
    private sealed class GitForge : ISdkContractForge
    {
        private readonly List<string> commits = [];

        public Dictionary<string, byte[]> Files { get; } = [];

        public List<(SdkRepository Repository, ContractRevision Contract)> Started { get; } = [];

        public bool Refusing { get; set; }

        public bool Silent { get; set; }

        /// <summary>The identifier of the repository that holds the name of the SDK repository.</summary>
        public string SdkId { get; set; } = "812734";

        /// <summary>How many times the commits of the contract were listed.</summary>
        public int Listed { get; private set; }

        public void Merge(string commit, byte[] contract)
        {
            commits.Insert(0, commit);
            Files[commit] = contract;
        }

        public Task<IReadOnlyList<ContractCommit>> CommitsOfAsync(ContractSource source, string? revision, CancellationToken cancellationToken)
        {
            Listed++;
            return Silent ? throw new SdkRepositoryForgeUnavailableException(Forge.GitHub)
                : Task.FromResult<IReadOnlyList<ContractCommit>>((source.Repository.Value, source.Path.Value, revision) == (ContractRepository, ContractPath, "main") ? [.. commits.Select(commit => new ContractCommit(commit))] : []);
        }

        public Task<byte[]?> FileAtAsync(ContractOrigin origin, CancellationToken cancellationToken) => Task.FromResult(Files.GetValueOrDefault(origin.Commit.Value));

        public Task StartAsync(SdkRepository repository, ContractRevision contract, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Refusing)
            {
                throw new SdkRepositoryForgeUnavailableException(Forge.GitHub);
            }

            Started.Add((repository, contract));
            return Task.CompletedTask;
        }

        public Task<SdkRepositoryIdentity?> IdentityOfAsync(RepositoryName repository, CancellationToken cancellationToken) =>
            Task.FromResult(repository.Value == Sdk ? new SdkRepositoryIdentity(SdkId, "main") : null);
    }

    /// <summary>The journal, after whose writing Foundry is asked to stop, when a scenario says so.</summary>
    private sealed class StoppingJournal(ISdkContractImportJournalGateway journal, CancellationTokenSource? stopping) : ISdkContractImportJournalGateway
    {
        public Task<SdkContractImports> ReadAsync(CancellationToken cancellationToken) => journal.ReadAsync(cancellationToken);

        public async Task RecordAsync(SdkContractImportId id, SdkContractImported imported, CancellationToken cancellationToken)
        {
            await journal.RecordAsync(id, imported, cancellationToken);
            await (stopping?.CancelAsync() ?? Task.CompletedTask);
        }
    }

    private sealed class ManualTime(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>The instance the command line asks, as the CI: its use cases, called without HTTP.</summary>
    private sealed class FoundryInProcess(SdkRegenerationSteps steps) : IImportedSdkContractsGateway
    {
        public Task<SdkContractViewModel> DescribedAsync(SdkTarget target, ContractReference? reference, CancellationToken cancellationToken) =>
            steps.DescribeAsync(SignedInUser.MemberOf(), new ReadSdkContractQuery(target, steps.running, reference));

        public async Task<SdkContract> ContractAsync(SdkTarget target, SdkContractViewModel described, CancellationToken cancellationToken)
        {
            var bytes = await steps.FileAsync(new ContractReference(new RepositoryName(Forge.GitHub, described.Repository), new ContractCommit(described.Commit)));
            return new SdkContract(ApiIdentity.Of(described.Api, described.Version), new YamlMockServedContracts().PointedAt(System.Text.Encoding.UTF8.GetString(bytes), MockAddress.Served(described.Mock)!));
        }
    }
}
