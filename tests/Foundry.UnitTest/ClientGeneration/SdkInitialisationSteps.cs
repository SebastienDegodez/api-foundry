using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.Forges;
using Foundry.UnitTest.Authorization;
using Reqnroll;
using YamlDotNet.RepresentationModel;

// Bindings of sdk-initialisation.feature: the initialisation of the SDK repository of an API (EP-007), at the use-case level.
// InitialiseSdkRepositoryUseCase and ReadApiSdkRepositoriesUseCase read the catalogue the last pass kept (in memory) through
// its published OwnedContracts, the text Microcks holds (tests/Resources/reference/kiota-client) pointed at the mock by the
// real YAML adapter, the SDK repositories in the real FileSdkRepositories of a folder of their own, the Kiota Foundry pins
// (the real PinnedKiota) and the version installed (a double). The real KiotaSdkProjects writes the project from its model,
// Kiota itself a double that writes as Kiota does in the folder it is given; the real ForgeSdkInitialisations writes the
// title, the body and the manifest, the forge a double that records the pull requests and merges them, or does not answer. Kiota itself, the
// GitHub App against GitHub simulated by Microcks, the CI of the model and the refusals as ProblemDetails are
// Foundry.IntegrationTest.

namespace Foundry.UnitTest.ClientGeneration;

[Binding]
[Scope(Tag = "sdk-initialisation")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class SdkInitialisationSteps : IDisposable
{
    private const string Repository = "payments-team/acme-payments-sdk-dotnet";

    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "ClientGeneration", "reference");

    private static readonly DateTimeOffset PassedAt = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);

    private static readonly Uri Mocks = new("http://microcks.acme.internal:8080");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-sdk-initialisation-").FullName;
    private readonly List<CatalogueEntry> entries = [];
    private readonly InstalledKiota installed = new();
    private readonly WritingKiota kiota = new();
    private readonly RecordingForge forge = new();
    private Exception? refusal;
    private IReadOnlyList<SdkRepositoryViewModel> tab = [];

    private FileSdkRepositories Store => new(folder);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Given(@"^l'API acme-payments en version 2\.3\.0, avec 14 opérations, propriété de payments-team$")]
    public void AcmePayments() => entries.Add(Entry("acme-payments", "2.3.0", "payments-team"));

    [Given(@"^l'API ([\w-]+) en version ([\d.]+), propriété de ([\w-]+), sans dépôt SDK$")]
    public void AnApiWithoutSdkRepository(string api, string version, string team) => entries.Add(Entry(api, version, team));

    [Given(@"^l'API ([\w-]+), propriété de ([\w-]+), dont le contrat n'est que proposé d'après son trafic$")]
    public void AnApiWithAProposedContract(string api, string team) =>
        entries.Add(CatalogueEntry.WithoutContract(
            new ServedApi(ApiIdentity.Of(api, "0.1.0"), ApiProtocol.Rest),
            ApiOwner.Of([new TeamSpaceId(team)]),
            new ContractProposal(
                new Foundry.Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(PassedAt.AddDays(-3), null)),
                new ProposedShape([new ShapeOperation(new ShapeRoute("GET", "/entries"), [])]))));

    [Given(@"^GitHub ne répond pas$")]
    public void GitHubDoesNotAnswer() => forge.Silent = true;

    [Given(@"^([\w/.-]+) donné comme dépôt SDK (\.NET|Python|Java) d'([\w-]+)$")]
    public Task Given(string repository, string language, string api) =>
        Store.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(new SdkTarget(new ApiName(api), SdkLanguages.Named(language)), new RepositoryName(Forge.GitHub, repository)), TestContext.Current.CancellationToken);

    [Given(@"^([\w/.-]+), sur Azure DevOps, donné comme dépôt SDK \.NET d'([\w-]+)$")]
    public Task GivenOnAzureDevOps(string repository, string api) =>
        Store.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(Target(api), new RepositoryName(Forge.AzureDevOps, repository)), TestContext.Current.CancellationToken);

    [Given(@"^Azure DevOps refuse le pipeline$")]
    public void AzureDevOpsRefusesThePipeline() => forge.RefusesPipelines = true;

    [Given(@"^Kiota est installé à la version épinglée par Foundry$")]
    public void KiotaIsInstalled() => installed.Version = new PinnedKiota().Generator().Version;

    [Given(@"^Kiota n'est pas installé$")]
    public void KiotaIsNotInstalled() => installed.Version = null;

    [Given(@"^la PR d'initialisation ouverte et non mergée$")]
    public async Task TheInitialisationIsOpen()
    {
        await InitialiseAsync("payments-team", Target("acme-payments"));
        Assert.Single(forge.Opened);
        forge.Opened.Clear();
    }

    [Given(@"^la PR d'initialisation mergée$")]
    public async Task TheInitialisationIsMerged()
    {
        await TheInitialisationIsOpen();
        forge.MergeAll();
    }

    [When(@"^(?:Inès|Karim), (?:membre de )?((?:Lecteur de )?\S+), initialise le dépôt SDK (\.NET|Python|Java) d'([\w-]+)$")]
    public async Task Initialises(string team, string language, string api) =>
        refusal = await Record.ExceptionAsync(() => InitialiseAsync(team, new SdkTarget(new ApiName(api), SdkLanguages.Named(language))));

    [When(@"^(?:Inès|Karim), (?:membre de )?((?:Lecteur de )?\S+), ouvre l'onglet « SDK » d'([\w-]+)$")]
    public async Task OpensTheTab(string team, string api) => tab = await ReadAsync(team, api);

    [Then(@"^une PR « (.+) » est ouverte dans ([\w/.-]+) depuis la branche ([\w/.-]+)$")]
    public void APullRequestIsOpened(string title, string repository, string branch)
    {
        Assert.Null(refusal);
        var (opened, pullRequest) = Assert.Single(forge.Opened);
        Assert.Equal((repository, branch, title), (opened.Value, pullRequest.Branch.Value, pullRequest.Title));
    }

    [Then(@"^Kiota a lu le contrat ([\d.]+) dont le seul serveur est le mock d'([\w-]+)$")]
    public void KiotaReadTheContractOnTheMock(string version, string api)
    {
        var plan = Assert.Single(kiota.Plans);
        Assert.Equal(ApiIdentity.Of(api, version), plan.Api);
        var contract = new YamlStream();
        contract.Load(new StringReader(plan.Contract));
        var servers = (YamlSequenceNode)((YamlMappingNode)contract.Documents[0].RootNode).Children[new YamlScalarNode("servers")];
        Assert.Equal([MockAddress.Of(Mocks, ApiIdentity.Of(api, version)).Value], servers.Children.Select(server => ((YamlMappingNode)server).Children[new YamlScalarNode("url")].ToString()));
    }

    [Then(@"^elle contient ([\w/.]+)/ écrit par Kiota pour les 14 opérations avec kiota-lock\.json$")]
    public void ItHoldsTheGeneratedCode(string generated)
    {
        var plan = Assert.Single(kiota.Plans);
        Assert.Equal((generated, "AcmePaymentsClient", "AcmePayments.Client", "csharp"), (plan.Folder, plan.ClassName, plan.Namespace, plan.Language));
        Assert.Equal(14, plan.Contract.Split('\n').Count(line => line.TrimStart().StartsWith("operationId: ", StringComparison.Ordinal)));
        var paths = Paths();
        Assert.Contains(generated + "/AcmePaymentsClient.cs", paths);
        Assert.Contains(generated + "/kiota-lock.json", paths);
        // The lock names the contract the repository holds, so that the team generates again from it.
        Assert.Equal("contract/acme-payments.yaml", plan.ContractFile);
        Assert.DoesNotContain(generated + "/.kiota.log", paths);
    }

    [Then(@"^elle contient ([\w/.]+)/ que Kiota écrit en (Python|Java) sous l'espace de noms ([\w.]+)$")]
    public void ItHoldsTheGeneratedCode(string generated, string language, string space)
    {
        var plan = Assert.Single(kiota.Plans);
        Assert.Equal((generated, "AcmePaymentsClient", space, SdkLanguages.Named(language).Value), (plan.Folder, plan.ClassName, plan.Namespace, plan.Language));
        Assert.Contains(generated + "/kiota-lock.json", Paths());
    }

    [Then(@"^elle ne contient aucun projet \.NET$")]
    public void ItHoldsNoDotNetProject() => Assert.DoesNotContain(Paths(), path => path.EndsWith(".csproj", StringComparison.Ordinal));

    [Then(@"^la CI du dépôt installe le client par pip puis lance ses tests, sur Python ([\d.]+) et ([\d.]+)$")]
    public void TheCiInstallsAndTests(string oldest, string latest)
    {
        var build = ((YamlMappingNode)Workflow().Children["jobs"]).Children["build"];
        Assert.Equal("python -m pip install \".[test]\"\npython -m pytest", Script((YamlMappingNode)build));
        Assert.Equal([oldest, latest], ((YamlSequenceNode)build["strategy"]["matrix"]["python"]).Select(version => version.ToString()));
    }

    [Then(@"^la CI du dépôt compile le client et lance son test par Maven, sur Java (\d+) et (\d+)$")]
    public void TheCiBuildsWithMaven(string oldest, string latest)
    {
        var build = ((YamlMappingNode)Workflow().Children["jobs"]).Children["build"];
        Assert.Equal("mvn --batch-mode --no-transfer-progress verify", Script((YamlMappingNode)build));
        Assert.Equal([oldest, latest], ((YamlSequenceNode)build["strategy"]["matrix"]["java"]).Select(version => version.ToString()));
    }

    [Then(@"^le test Java appelle (.+) sur le mock et attend (\d+)$")]
    public void TheJavaTestCalls(string call, string status)
    {
        var test = File("src/test/java/acmepayments/client/MockTest.java");
        Assert.Contains("aimedClient." + call, test, StringComparison.Ordinal);
        Assert.Contains("assertEquals(" + status + ", lastStatus);", test, StringComparison.Ordinal);
    }

    [Then(@"^Dependabot propose ensemble les versions mineures et correctives des librairies com\.microsoft\.kiota du client Java, jamais une majeure$")]
    public void DependabotProposesTheRuntimeOfKiotaInJava()
    {
        var updates = DependabotUpdates.Of(File(".github/dependabot.yml"), "maven");
        var packages = new PinnedKiota().PackagesOf(ClientLanguage.Java).Select(package => package.Name).ToList();
        Assert.All(packages, package => Assert.Contains("<artifactId>" + package.Split(':')[1] + "</artifactId>", File("pom.xml"), StringComparison.Ordinal));
        var kiota = packages.Where(package => package.StartsWith("com.microsoft.kiota:", StringComparison.Ordinal)).ToList();
        Assert.All(kiota, package => Assert.Equal(["minor", "patch"], updates.ProposedOf(package)));
        Assert.Single(kiota.Select(updates.GroupOf).Distinct(), group => group is not null);
    }

    [Then(@"^les tests appellent (.+) sur le mock et attendent (\d+)$")]
    public void TheTestsCall(string call, string status)
    {
        var tests = File("tests/test_mock.py");
        Assert.Contains("client." + call, tests, StringComparison.Ordinal);
        Assert.Contains("assert statuses == [" + status + "]", tests, StringComparison.Ordinal);
    }

    [Then(@"^Dependabot propose ensemble les versions mineures et correctives des paquets microsoft-kiota du client Python, jamais une majeure$")]
    public void DependabotProposesTheRuntimeOfKiotaInPython()
    {
        var updates = DependabotUpdates.Of(File(".github/dependabot.yml"), "pip");
        var packages = new PinnedKiota().PackagesOf(ClientLanguage.Python).Select(package => package.Name).ToList();
        Assert.All(packages, package => Assert.Contains("\"" + package + ">=", File("pyproject.toml"), StringComparison.Ordinal));
        Assert.All(packages, package => Assert.Equal(["minor", "patch"], updates.ProposedOf(package)));
        Assert.Single(packages.Select(updates.GroupOf).Distinct(), group => group is not null);
        Assert.Equal(["major", "minor", "patch"], updates.ProposedOf("pytest"));
    }

    [Then(@"^elle contient (.+) et ([\w/.]+)$")]
    public void ItHolds(string files, string last)
    {
        var paths = Paths();
        Assert.All([.. files.Split(", "), last], file => Assert.Contains(file, paths));
    }

    [Then(@"^elle ne contient rien de GitHub$")]
    public void ItHoldsNothingOfGitHub() => Assert.All(Assert.Single(forge.Opened).PullRequest.Files, file =>
    {
        Assert.DoesNotContain(".github", file.Path, StringComparison.OrdinalIgnoreCase);
        // The command line of Foundry is published there, whatever the forge of the repository.
        Assert.DoesNotContain("github", file.Content.Replace("https://github.com/SebastienDegodez/api-foundry/releases/", string.Empty, StringComparison.Ordinal), StringComparison.OrdinalIgnoreCase);
    });

    [Then(@"^l'onglet « SDK » d'([\w-]+) montre la PR ouverte sur Azure DevOps$")]
    public async Task TheTabShowsTheAzurePullRequest(string api)
    {
        var shown = Assert.Single(await ReadAsync("payments-team", api));
        Assert.Equal((SdkRepositoryViewModel.Initializing, "https://dev.azure.com/contoso/payments/_git/acme-payments-sdk-dotnet"), (shown.State, shown.Address));
        Assert.NotNull(shown.PullRequest);
    }

    [Then(@"^le pipeline lance les mêmes commandes de publication et de test que la CI de GitHub$")]
    public void ThePipelineRunsTheSameCommands()
    {
        var contract = new SdkContract(ApiIdentity.Of("acme-payments", "2.3.0"), Assert.Single(kiota.Plans).Contract);
        var gitHub = new KiotaSdkProjects(kiota.GenerateAsync, new PinnedKiota()).CreatedOnce(SdkProject.Of(new SdkTarget(contract.Api.Name, ClientLanguage.CSharp)), contract, Forge.GitHub);
        var ci = Yaml(Assert.Single(gitHub.All, file => file.Path == ".github/workflows/ci.yml").Content);

        Assert.Equal(Script(Assert.Single(Jobs(ci), job => job.Children["name"].ToString() == "Native AOT and tests against the mock")), AzureScript("Native AOT and tests against the mock"));
    }

    [Then(@"^il porte le contrôle « (.+) », avec les options que Foundry a données à Kiota$")]
    public void ThePipelineHoldsTheCheck(string check)
    {
        var plan = Assert.Single(kiota.Plans);
        var variables = (YamlMappingNode)((YamlSequenceNode)AzureJob(check).Children["steps"]).Children.Cast<YamlMappingNode>().Last().Children["env"];

        Assert.Equal((plan.Folder, plan.ContractFile), (variables.Children["GENERATED"].ToString(), variables.Children["CONTRACT"].ToString()));
        Assert.Equal("src/AcmePayments.Client/Custom", variables.Children["CUSTOM"].ToString());
        Assert.Contains($"-l {plan.Language} ", AzureScript(check), StringComparison.Ordinal);
        Assert.Contains($"-c {plan.ClassName} -n {plan.Namespace} --clean-output --exclude-backward-compatible", AzureScript(check), StringComparison.Ordinal);
    }

    [Then(@"^la PR dit que azure-pipelines-regenerate\.yml régénérera le client quand un nouveau contrat est en vigueur$")]
    public void ThePullRequestSaysWhatRegenerates() =>
        Assert.Contains("azure-pipelines-regenerate.yml", AzureBody(), StringComparison.Ordinal);

    [Then(@"^la PR donne le lien de l'exécution du pipeline$")]
    public void ThePullRequestLinksItsRun() => Assert.Contains("[son exécution](https://dev.azure.com/contoso/payments/_build/results?buildId=1201)", AzureBody(), StringComparison.Ordinal);

    [Then(@"^elle nomme, pour l'identité de build du projet payments, les droits d'écrire le code, de créer une branche et de contribuer aux PR$")]
    public void ThePullRequestNamesTheRights()
    {
        var body = AzureBody();
        Assert.Contains("« payments Build Service (contoso) »", body, StringComparison.Ordinal);
        Assert.EndsWith("trois droits sur ce dépôt à son identité de build, « payments Build Service (contoso) » :\n\n- écrire le code (Contribute) ;\n- créer une branche (Create branch) ;\n- contribuer aux PR (Contribute to pull requests).\n\n"
            + "Si une autre personne a créé la branche foundry/regenerate-sdk-dotnet, il faut aussi Force push. Si la branche par défaut n'est ni main ni master, ajoutez-la sous « schedules » dans azure-pipelines-regenerate.yml et sous « trigger » dans azure-pipelines.yml : sans cela, aucun contrôle ne tourne la nuit.", body, StringComparison.Ordinal);
    }

    [Then(@"^Foundry refuse : Azure DevOps n'a pas pris le pipeline de ([\w/.-]+)$")]
    public void RefusedAsPipeline(string repository) => Assert.Equal(repository, Assert.IsType<SdkPipelineRefusedException>(refusal).Repository.Value);

    [Then(@"^le manifeste classe ([\w/.]+) et ([\w/.-]+) en « généré » et les autres fichiers en « créé une fois »$")]
    public void TheManifestSaysWhoOwnsWhat(string generated, string contract)
    {
        using var manifest = JsonDocument.Parse(File(ForgeSdkInitialisations.ManifestPath));
        var listed = manifest.RootElement.GetProperty("files").EnumerateArray()
            .Select(entry => (entry.GetProperty("path").GetString()!, entry.GetProperty("owner").GetString()!)).ToList();
        Assert.Equal([(generated, "generated"), (contract, "generated")], listed.Take(2));
        var createdOnce = Paths().Where(path => !path.StartsWith(generated, StringComparison.Ordinal) && path != contract && path != ForgeSdkInitialisations.ManifestPath);
        Assert.Equal([.. createdOnce.Select(path => (path, "createdOnce"))], listed.Skip(2));
        Assert.Equal(("acme-payments", "2.3.0"), (manifest.RootElement.GetProperty("api").GetString(), manifest.RootElement.GetProperty("contract").GetString()));
    }

    [Then(@"^Dependabot, dans le dépôt, ne propose aucune version de l'outil Kiota de \.config/dotnet-tools\.json$")]
    public void DependabotNeverProposesTheKiotaTool()
    {
        using var tools = JsonDocument.Parse(File(".config/dotnet-tools.json"));
        var tool = Assert.Single(tools.RootElement.GetProperty("tools").EnumerateObject()).Name;

        Assert.Empty(NuGetUpdates().ProposedOf(tool));
    }

    [Then(@"^il propose ensemble les versions mineures et correctives des paquets Microsoft\.Kiota du client, jamais une majeure$")]
    public void DependabotProposesTheRuntimeOfKiotaTogether()
    {
        var packages = System.Xml.Linq.XDocument.Parse(File("src/AcmePayments.Client/AcmePayments.Client.csproj"))
            .Descendants("PackageReference").Select(package => package.Attribute("Include")!.Value).ToList();
        var updates = NuGetUpdates();

        Assert.NotEmpty(packages);
        Assert.All(packages, package => Assert.Equal(["minor", "patch"], updates.ProposedOf(package)));
        Assert.Single(packages.Select(updates.GroupOf).Distinct(), group => group is not null);
    }

    [Then(@"^il propose toute version des autres paquets NuGet$")]
    public void DependabotProposesTheOtherPackages() =>
        Assert.All(["xunit.v3", "Microcks.Testcontainers"], package => Assert.Equal(["major", "minor", "patch"], NuGetUpdates().ProposedOf(package)));

    [Then(@"^la CI du dépôt porte le contrôle « (.+) », qui ne fait que lire le dépôt$")]
    public void TheCiHoldsTheCheck(string check)
    {
        var ci = Workflow();

        Assert.Equal("contents: read", string.Join(", ", ((YamlMappingNode)ci.Children["permissions"]).Children.Select(right => right.Key + ": " + right.Value)));
        Assert.Single(Jobs(ci), job => job.Children["name"].ToString() == check);
        Assert.All(Jobs(ci), job => Assert.DoesNotContain("permissions", job.Children.Keys.Select(key => key.ToString())));
    }

    [Then(@"^il régénère ([\w/.]+)/ depuis ([\w/.-]+) avec les options que Foundry a données à Kiota$")]
    public void TheCheckGeneratesAsFoundryDid(string generated, string contract)
    {
        var plan = Assert.Single(kiota.Plans);
        var check = GeneratedCodeCheck();

        Assert.Equal((generated, contract), (plan.Folder, plan.ContractFile));
        Assert.Equal((generated, contract), (Variable(check, "GENERATED"), Variable(check, "CONTRACT")));
        Assert.Contains($"-l {plan.Language} ", Script(check), StringComparison.Ordinal);
        Assert.Contains($"-c {plan.ClassName} -n {plan.Namespace} --clean-output --exclude-backward-compatible", Script(check), StringComparison.Ordinal);
    }

    [Then(@"^il indique ([\w/.]+)/ pour les ajouts de l'équipe$")]
    public void TheCheckPointsToTheFolderOfTheTeam(string custom) => Assert.Equal(custom, Variable(GeneratedCodeCheck(), "CUSTOM"));

    [Then(@"^l'onglet « SDK » d'([\w-]+) montre \.NET en cours d'initialisation avec le lien vers la PR$")]
    public async Task TheTabShowsThePullRequest(string api)
    {
        var shown = Assert.Single(await ReadAsync("payments-team", api));
        Assert.Equal(
            new SdkRepositoryViewModel(api, "csharp", "github", Repository, SdkRepositoryViewModel.Initializing)
            {
                PullRequest = RecordingForge.PullRequest.AbsoluteUri,
                Address = "https://github.com/" + Repository,
            },
            shown);
    }

    [Then(@"^aucune nouvelle PR n'est ouverte$")]
    public void NoPullRequestIsOpened() => Assert.Empty(forge.Opened);

    [Then(@"^l'onglet montre \.NET à jour du contrat ([\d.]+) dans ([\w/.-]+)$")]
    public void TheTabShowsItUpToDate(string contract, string repository) =>
        Assert.Equal(
            new SdkRepositoryViewModel("acme-payments", "csharp", "github", repository, SdkRepositoryViewModel.UpToDate)
            {
                Contract = contract,
                Address = "https://github.com/" + repository,
            },
            Assert.Single(tab));

    [Then(@"^il voit \.NET à initialiser dans ([\w/.-]+)$")]
    public void TheTabShowsItToInitialise(string repository)
    {
        var shown = Assert.Single(tab);
        Assert.Equal((repository, SdkRepositoryViewModel.ToInitialize, null), (shown.Repository, shown.State, shown.PullRequest));
    }

    [Then(@"^il voit \.NET dans un état inconnu dans ([\w/.-]+)$")]
    public void TheTabShowsItUnknown(string repository)
    {
        var shown = Assert.Single(tab);
        Assert.Equal((repository, SdkRepositoryViewModel.Unknown, null, null), (shown.Repository, shown.State, shown.PullRequest, shown.Contract));
    }

    [Then(@"^le dépôt est un lien vers (\S+)$")]
    public void TheRepositoryIsALink(string address) => Assert.Equal(address, Assert.Single(tab).Address);

    [Then(@"^l'initialisation (?:ne lui est plus|ne lui est pas) proposée$")]
    public void TheInitialisationIsNotOffered() => Assert.False(Assert.Single(tab).Initializable);

    [Then(@"^l'initialisation lui est proposée$")]
    public void TheInitialisationIsOffered() => Assert.True(Assert.Single(tab).Initializable);

    [Then(@"^Foundry refuse : le dépôt ([\w/.-]+) est déjà initialisé sur le contrat ([\d.]+)$")]
    public void RefusedAsInitialised(string repository, string contract)
    {
        var initialised = Assert.IsType<SdkRepositoryAlreadyInitialisedException>(refusal);
        Assert.Equal((repository, contract), (initialised.Repository.Value, initialised.Contract.Value));
    }

    [Then(@"^Foundry refuse : seule l'équipe propriétaire d'([\w-]+) initialise son dépôt SDK$")]
    public void RefusedAsNotOwner(string api) =>
        Assert.Equal(new ApiName(api), Assert.IsType<SdkInitialisationReservedToOwnerTeamException>(refusal).Api);

    [Then(@"^Foundry refuse : il ne sait pas où en est ([\w/.-]+)$")]
    public void RefusedAsUnknown(string repository) =>
        Assert.Equal(repository, Assert.IsType<SdkRepositoryStateUnknownException>(refusal).Repository.Value);

    [Then(@"^Foundry refuse : ([\w-]+) n'a pas de contrat en vigueur dont initialiser son SDK$")]
    public void RefusedAsNoContractInForce(string api) =>
        Assert.Equal(new ApiName(api), Assert.IsType<SdkContractNotInForceException>(refusal).Api);

    [Then(@"^Foundry refuse en nommant la version de Kiota épinglée$")]
    public void RefusedNamingThePinnedKiota() =>
        Assert.Equal(new PinnedKiota().Generator().Version, Assert.IsType<ClientGeneratorMissingException>(refusal).Expected);

    [Then(@"^Foundry refuse : ([\w-]+) n'a pas de dépôt SDK \.NET donné à Foundry$")]
    public void RefusedAsNotGiven(string api) =>
        Assert.Equal(Target(api), Assert.IsType<SdkRepositoryNotGivenException>(refusal).Target);

    private Task InitialiseAsync(string team, SdkTarget target)
    {
        var user = SignedInUser.Described(team);
        return new InitialiseSdkRepositoryUseCase(user, Store, Sources(), new KiotaSdkProjects(kiota.GenerateAsync, new PinnedKiota()), Initialisations())
            .HandleAsync(new InitialiseSdkRepositoryCommand(new SdkInitialisationId(Guid.NewGuid()), target), TestContext.Current.CancellationToken);
    }

    private Task<IReadOnlyList<SdkRepositoryViewModel>> ReadAsync(string team, string api) =>
        new ReadApiSdkRepositoriesUseCase(Store, new CatalogueSdkApiSightings(new SeenApis(new Kept(Catalogue())), new ContractsInForce(new Kept(Catalogue()), null!, null)), SignedInUser.Described(team), Initialisations(), Sources())
            .HandleAsync(new ReadApiSdkRepositoriesQuery(new ApiName(api)), TestContext.Current.CancellationToken);

    private CatalogueSdkSources Sources() =>
        new(new OwnedContracts(new Kept(Catalogue()), new MicrocksTexts(), new YamlMockServedContracts(), Mocks),
            new PinnedKiota(), installed, OfferedLanguages.All);

    private ForgeSdkInitialisations Initialisations() =>
        new(new Dictionary<Forge, ISdkRepositoryForge> { [Forge.GitHub] = forge, [Forge.AzureDevOps] = forge }, new FrenchTeams(), new Uri("https://github.com/"));

    private InternalCatalogue Catalogue() => InternalCatalogue.Of(entries, PassedAt);

    private List<string> Paths() => [.. Assert.Single(forge.Opened).PullRequest.Files.Select(file => file.Path)];

    private string File(string path) => Assert.Single(Assert.Single(forge.Opened).PullRequest.Files, file => file.Path == path).Content;

    private DependabotUpdates NuGetUpdates() => DependabotUpdates.Of(File(".github/dependabot.yml"), "nuget");

    private YamlMappingNode Workflow() => Yaml(File(".github/workflows/ci.yml"));

    private static YamlMappingNode Yaml(string text)
    {
        var yaml = new YamlStream();
        yaml.Load(new StringReader(text));
        return (YamlMappingNode)yaml.Documents[0].RootNode;
    }

    /// <summary>The description of the pull request on Azure DevOps, whose pipeline runs before it is opened.</summary>
    private string AzureBody()
    {
        var opened = Assert.Single(forge.Opened).PullRequest;
        return opened.Body + opened.OfRun(new Uri("https://dev.azure.com/contoso/payments/_build/results?buildId=1201"));
    }

    private YamlMappingNode AzureJob(string name) =>
        Assert.Single(((YamlSequenceNode)Yaml(File("azure-pipelines.yml")).Children["jobs"]).Children.Cast<YamlMappingNode>(), job => job.Children["displayName"].ToString() == name);

    private string AzureScript(string job) => Commands(AzureJob(job), "bash");

    private YamlMappingNode GeneratedCodeCheck() => Assert.Single(Jobs(Workflow()), job => job.Children["name"].ToString() == "Code généré intact");

    private static IEnumerable<YamlMappingNode> Jobs(YamlMappingNode ci) => ((YamlMappingNode)ci.Children["jobs"]).Children.Values.Cast<YamlMappingNode>();

    private static string Variable(YamlMappingNode job, string name) => ((YamlMappingNode)job.Children["env"]).Children[name].ToString();

    private static string Script(YamlMappingNode job) => Commands(job, "run");

    private static string Commands(YamlMappingNode job, string kind) =>
        string.Join('\n', ((YamlSequenceNode)job.Children["steps"]).Children.Cast<YamlMappingNode>()
            .Where(step => step.Children.ContainsKey(kind)).Select(step => step.Children[kind].ToString()));

    private static SdkTarget Target(string api) => new(new ApiName(api), ClientLanguage.CSharp);

    private static CatalogueEntry Entry(string api, string version, string team) =>
        new(new ServedApi(ApiIdentity.Of(api, version), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(team)]), new ImportDate(PassedAt)));

    /// <summary>Kiota as the instance runs it: at a version, or none.</summary>
    private sealed class InstalledKiota : IInstalledClientGeneratorGateway
    {
        public GeneratorVersion? Version { get; set; }

        public Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken) => Task.FromResult(Version);
    }

    /// <summary>Kiota, writing in the folder of the plan as Kiota does: the client, a model, its lock file and its log.</summary>
    private sealed class WritingKiota
    {
        public List<ApiClientPlanViewModel> Plans { get; } = [];

        public async Task GenerateAsync(ApiClientPlanViewModel plan, string repository, CancellationToken cancellationToken)
        {
            Plans.Add(plan);
            var generated = Path.Combine(repository, plan.Folder);
            Directory.CreateDirectory(Path.Combine(generated, "Models"));
            await System.IO.File.WriteAllTextAsync(Path.Combine(generated, plan.ClassName + ".cs"), "namespace " + plan.Namespace + ";\n", cancellationToken);
            await System.IO.File.WriteAllTextAsync(Path.Combine(generated, "Models", "Refund.cs"), "namespace " + plan.Namespace + ".Models;\n", cancellationToken);
            await System.IO.File.WriteAllTextAsync(Path.Combine(generated, "kiota-lock.json"),
                $$"""{"descriptionLocation": "{{Path.GetRelativePath(plan.Folder, plan.ContractFile)}}", "kiotaVersion": "{{plan.GeneratorVersion}}", "clientClassName": "{{plan.ClassName}}"}""", cancellationToken);
            await System.IO.File.WriteAllTextAsync(Path.Combine(generated, ".kiota.log"), "Warning: KiotaBuilder Unable to check for updates\n", cancellationToken);
        }
    }

    /// <summary>GitHub as Foundry's application sees it: the pull requests opened, then merged; or no answer at all.</summary>
    private sealed class RecordingForge : ISdkRepositoryForge
    {
        public static readonly Uri PullRequest = new("https://github.com/payments-team/acme-payments-sdk-dotnet/pull/1");

        private readonly Dictionary<(RepositoryName, BranchName), Uri> open = [];
        private readonly Dictionary<(RepositoryName, string), string> files = [];

        public List<(RepositoryName Repository, SdkPullRequest PullRequest)> Opened { get; } = [];

        private readonly List<(RepositoryName Repository, SdkPullRequest PullRequest)> all = [];

        public bool Silent { get; set; }

        public bool RefusesPipelines { get; set; }

        public Task<SdkRepositoryReading?> ReadAsync(RepositoryName repository, string manifest, BranchName branch, CancellationToken cancellationToken) =>
            Silent
                ? throw new SdkRepositoryForgeUnavailableException(Forge.GitHub)
                : Task.FromResult<SdkRepositoryReading?>(new SdkRepositoryReading(files.GetValueOrDefault((repository, manifest)), open.GetValueOrDefault((repository, branch))));

        public Task<SdkRegenerationReading?> RegenerationAsync(RepositoryName repository, string manifest, BranchName branch, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task OpenAsync(RepositoryName repository, SdkPullRequest pullRequest, CancellationToken cancellationToken)
        {
            if (RefusesPipelines)
            {
                throw new SdkPipelineRefusedException(repository);
            }

            Opened.Add((repository, pullRequest));
            all.Add((repository, pullRequest));
            open[(repository, pullRequest.Branch)] = PullRequest;
            return Task.CompletedTask;
        }

        /// <summary>Every pull request opened is merged: its files land on the default branch, it is no longer open.</summary>
        public void MergeAll()
        {
            foreach (var (repository, pullRequest) in all)
            {
                pullRequest.Files.ToList().ForEach(file => files[(repository, file.Path)] = file.Content);
                open.Remove((repository, pullRequest.Branch));
            }
        }
    }

    /// <summary>Every team writes its pull requests in French.</summary>
    private sealed class FrenchTeams : ITeamSpaceSettings
    {
        public ValueTask<string> PullRequestLanguageOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult("fr");

        public ValueTask<GenerationSettings> GenerationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<GenerationSettings?> GenerationIfSeededAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<IReadOnlyList<DictionaryValues>> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<AiChoice> AiChoiceOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<DisabledAlgorithms> DisabledAlgorithmsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class Kept(InternalCatalogue catalogue) : IKeptCatalogueGateway
    {
        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(catalogue);
    }

    /// <summary>Microcks, holding the text of acme-payments 2.3.0 only.</summary>
    private sealed class MicrocksTexts : IApiContractTextsGateway
    {
        public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult(api == ApiIdentity.Of("acme-payments", "2.3.0")
                ? new ImportedContractText("acme-payments-2.3.0.yaml", System.IO.File.ReadAllText(Path.Combine(Contracts, "acme-payments-2.3.0.yaml")))
                : null);

        public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) =>
            ValueTask.FromResult<CatalogueOperationDescription?>(null);

        public ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<CatalogueOperationDescription?>(null);
    }
}
