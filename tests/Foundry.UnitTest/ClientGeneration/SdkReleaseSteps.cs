using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Reqnroll;

// Bindings of sdk-release.feature: the version and the entry of the changelog a regeneration writes (EP-007), at the use-case
// level: the real PlanSdkRegenerationUseCase and its real adapters on a repository written by the initialisation, the contracts
// classified by the real diff.classifier v1. The instance and Kiota are doubles; the pull request still open is the folder the
// workflow gives, filled with what the last regeneration wrote. The workflow and the real Kiota are Foundry.IntegrationTest.

namespace Foundry.UnitTest.ClientGeneration;

[Binding]
[Scope(Tag = "sdk-release")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class SdkReleaseSteps : IDisposable
{
    private const string Page = "https://foundry.acme.internal/#changes/acme-payments";
    private const string Changelog = "CHANGELOG.md";
    private const string RefundsList = "    get:\n      operationId: refunds.list\n      responses:\n        '200':\n          description: The refunds\n";
    private const string PaymentsCancel = "  /payments/{paymentId}/cancel:\n    post:\n      operationId: payments.cancel\n      responses:\n        '204':\n          description: Cancelled\n";

    private const string FirstContract = """
        openapi: 3.0.3
        info:
          title: acme-payments
          version: "2.3.0"
        servers:
          - url: http://microcks.acme.internal
        paths:
          /refunds:
            post:
              operationId: refunds.create
              responses:
                '201':
                  description: The refund
                  content:
                    application/json:
                      schema:
                        $ref: '#/components/schemas/Refund'
        components:
          schemas:
            Refund:
              type: object
              required: [refundId]
              properties:
                refundId:
                  type: string

        """;


    private readonly string root = Directory.CreateTempSubdirectory("foundry-sdk-release-").FullName;
    private readonly Instance instance = new(FirstContract);
    private Dictionary<string, byte[]> opened = [];
    private Dictionary<string, byte[]> main = [];

    private string? announced;

    private SdkProject Project { get; set; } = SdkProject.Of(new SdkTarget(new ApiName("acme-payments"), ClientLanguage.CSharp));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string Clone => Path.Combine(root, "clone");

    private string Proposed => Path.Combine(root, "proposed");

    public void Dispose() => Directory.Delete(root, recursive: true);

    [Given(@"^le SDK d'acme-payments en version 1\.3\.0, généré depuis le contrat 2\.3\.0$")]
    public async Task TheSdk()
    {
        var contract = instance.Contract;
        var projects = new KiotaSdkProjects(GenerateAsync, new PinnedKiota());
        var files = (await projects.GeneratedAsync(Project, contract, Token)).And(projects.CreatedOnce(Project, contract, Forge.GitHub));
        var target = new SdkTarget(contract.Api.Name, Project.Language);
        var initialisation = new SdkInitialisation(
            new SdkRepository(target, new RepositoryName(Forge.GitHub, "payments-team/acme-payments-sdk-dotnet")),
            new SdkManifest(new SdkBuild(contract.Api, new PinnedKiota().Generator().Version), files));
        foreach (var file in files.All.Append(new SdkFile(SdkManifestJson.Path, SdkManifestJson.Of(new SdkInitialisationId(Guid.NewGuid()), initialisation))))
        {
            Write(Clone, file.Path, file.Content);
        }

        Write(Clone, Project.File, Read(Project.File).Replace(Stated("1.0.0"), Stated("1.3.0"), StringComparison.Ordinal));
        Write(Clone, Changelog, Read(Changelog).Replace("## 1.0.0", "## 1.3.0\n\n- Écrit par l'équipe\n\n## 1.0.0", StringComparison.Ordinal));
    }

    [Given(@"^ce SDK est en (Python|Java)$")]
    public Task TheSdkIsIn(string language)
    {
        Directory.Delete(Clone, recursive: true);
        Project = SdkProject.Of(new SdkTarget(new ApiName("acme-payments"), SdkLanguages.Named(language)));
        return TheSdk();
    }

    [Given(@"^le projet Python dont la version est dynamique$")]
    public void TheVersionIsDynamic() => Write(Clone, Project.File, Read(Project.File).Replace(Stated("1.3.0"), "dynamic = [\"version\"]", StringComparison.Ordinal));

    [Given(@"^le projet Java dont la version est une propriété$")]
    public void TheVersionIsAProperty() => Write(Clone, Project.File, Read(Project.File).Replace(Stated("1.3.0"), "<version>${revision}</version>", StringComparison.Ordinal));

    [Given(@"^le contrat ([\d.]+) en vigueur, qui ajoute refunds\.list$")]
    public void AddsRefundsList(string version) => instance.Serves(version, contract => contract.Replace("  /refunds:\n", "  /refunds:\n" + RefundsList, StringComparison.Ordinal));

    [Given(@"^le contrat ([\d.]+) en vigueur, qui ajoute payments\.cancel$")]
    public void AddsPaymentsCancel(string version) => instance.Serves(version, contract => contract.Replace("paths:\n", "paths:\n" + PaymentsCancel, StringComparison.Ordinal));

    [Given(@"^le contrat ([\d.]+) en vigueur, qui renomme refundId en id dans la réponse de refunds\.create$")]
    public void RenamesRefundId(string version) => instance.Serves(version, contract => contract.Replace("refundId", "id", StringComparison.Ordinal));

    [Given(@"^le contrat ([\d.]+) en vigueur, qui ne change que des descriptions$")]
    public void ChangesDescriptions(string version) => instance.Serves(version, contract => contract.Replace("The refund", "The refund, once accepted", StringComparison.Ordinal));

    [Given(@"^le contrat ([\d.]+) en vigueur, qui renomme un schéma$")]
    public void RenamesASchema(string version) => instance.Serves(version, contract => contract.Replace("schemas/Refund", "schemas/Reimbursement", StringComparison.Ordinal).Replace("    Refund:", "    Reimbursement:", StringComparison.Ordinal));

    [Given(@"^le contrat ([\d.]+) en vigueur, qui ajoute une opération nommée « (.*) »$")]
    public void AddsAHostileOperation(string version, string name) =>
        instance.Serves(version, contract => contract.Replace("paths:\n", "paths:\n" + PaymentsCancel.Replace("payments.cancel", "\"" + name + "\"", StringComparison.Ordinal), StringComparison.Ordinal));

    [Given(@"^le contrat 2\.3\.0 de nouveau en vigueur$")]
    public void TheFirstContractAgain() => instance.Contract = new SdkContract(ApiIdentity.Of("acme-payments", "2.3.0"), FirstContract);

    [Given(@"^le guide de migration de ce renommage publié$")]
    public void TheGuideIsPublished() => instance.Guides = [new SdkGuidedChangeViewModel("POST /refunds", "201", ["body", "refundId"], "property", string.Empty, "removed")];

    [Given(@"^le portail ne montre plus ce guide$")]
    public void TheGuideIsGone() => instance.Guides = [];

    [Given(@"^la PR de régénération ouverte pour ce contrat$")]
    public async Task ThePullRequestIsOpen()
    {
        main = Files();
        await RegenerateAsync(null);
        foreach (var file in new[] { Project.File, Changelog, SdkManifestJson.Path })
        {
            Write(Proposed, file, Read(file));
        }

        Reset();
    }

    [Given(@"^l'équipe a remplacé sur la PR « (.*) » par « (.*) »$")]
    public void TheTeamRewords(string written, string reworded) => Edit(Changelog, written, reworded.Replace("\\n", "\n", StringComparison.Ordinal));

    [Given(@"^l'équipe a ajouté sur la PR, sous l'entrée 1\.4\.0, « (.*) »$")]
    public void TheTeamAdds(string line) => Edit(Changelog, "- Ajouté : `refunds.list`\n", "- Ajouté : `refunds.list`\n" + line + "\n");

    [Given(@"^l'équipe a mis sur la PR la version ([\d.]+)$")]
    public void TheTeamChooses(string version) => Edit(Project.File, Stated("1.4.0"), Stated(version));

    [Given(@"^l'équipe a remplacé la version ([\d.]+) de la PR par ([\d.]+)$")]
    public void TheTeamLowers(string deduced, string version) => Edit(Project.File, "<Version>" + deduced + "<", "<Version>" + version + "<");

    [Given(@"^le projet sans version$")]
    public void TheProjectStatesNoVersion() => Write(Clone, Project.File, Read(Project.File).Replace("    <Version>1.3.0</Version>\n", string.Empty, StringComparison.Ordinal));

    [Given(@"^le projet dont la version vient de MinVer$")]
    public void TheProjectUsesMinVer()
    {
        TheProjectStatesNoVersion();
        Write(Clone, Project.File, Read(Project.File).Replace("  <ItemGroup>\n", "  <ItemGroup>\n    <PackageReference Include=\"MinVer\" />\n", StringComparison.Ordinal));
    }

    [Given(@"^le projet en version ([\w.-]+)$")]
    public void TheProjectStates(string version) => Write(Clone, Project.File, Read(Project.File).Replace("<Version>1.3.0<", "<Version>" + version + "<", StringComparison.Ordinal));

    [Given(@"^le projet dont la version vient de \$\(ReleaseVersion\)$")]
    public void TheProjectStatesAnExpression() => TheProjectStates("$(ReleaseVersion)");

    [Given(@"^le CHANGELOG supprimé$")]
    public void NoChangelog() => File.Delete(Path.Combine(Clone, Changelog));

    [Given(@"^le CHANGELOG et le projet aux fins de ligne CRLF$")]
    public void CarriageReturns()
    {
        Write(Clone, Changelog, Read(Changelog).ReplaceLineEndings("\r\n"));
        Write(Clone, Project.File, Read(Project.File).ReplaceLineEndings("\r\n"));
    }

    [Given(@"^le contrat du dépôt SDK illisible$")]
    public void TheHeldContractIsUnreadable() => Write(Clone, Project.Contract, "paths: [");

    [When(@"^la CI du dépôt SDK régénère le SDK$")]
    public Task TheCiRegenerates()
    {
        Reset();
        main = Files();
        opened = Directory.Exists(Proposed) ? Files(Proposed) : [];
        return RegenerateAsync(Directory.Exists(Proposed) ? Proposed : null);
    }

    [Then(@"^le projet est en version ([\w.-]+)$")]
    public void TheProjectIsAt(string version)
    {
        Assert.Contains(Stated(version), Read(Project.File), StringComparison.Ordinal);
        AssertLineEndsKept(Project.File);
    }

    [Then(@"^la PR annonce la version ([\w.-]+)$")]
    public void ThePullRequestNames(string version)
    {
        Assert.Equal(version, announced);
        Assert.Contains(Stated(version), Read(Project.File), StringComparison.Ordinal);
    }

    [Then(@"^le projet n'a pas changé$")]
    public void TheProjectStays() => Assert.Equal(main[Project.File], Files()[Project.File]);

    [Then(@"^le CHANGELOG commence par :$")]
    public void TheChangelogStartsWith(string entry) => Assert.StartsWith("# Changelog\n\n" + entry.ReplaceLineEndings("\n") + "\n\n- Écrit par l'équipe\n", Read(Changelog), StringComparison.Ordinal);

    [Then(@"^l'entrée (.+) du CHANGELOG dit « (.*) »$")]
    public void TheEntrySays(string heading, string text)
    {
        Assert.Contains(text, EntryOf(heading), StringComparison.Ordinal);
        AssertLineEndsKept(Changelog);
    }

    [Then(@"^le CHANGELOG n'a qu'une entrée 1\.4\.0, qui dit « (.*) » et « (.*) »$")]
    public void OneEntry(string one, string other)
    {
        Assert.Equal(["1.4.0", "1.3.0", "1.0.0"], Headings());
        Assert.Contains(one, EntryOf("1.4.0"), StringComparison.Ordinal);
        Assert.Contains(other, EntryOf("1.4.0"), StringComparison.Ordinal);
        Assert.DoesNotContain("2.4.0", EntryOf("1.4.0"), StringComparison.Ordinal);
    }

    [Then(@"^le CHANGELOG n'a que les entrées 1\.4\.0 et 1\.3\.0$")]
    public void NoOtherEntry() => Assert.Equal(["1.4.0", "1.3.0", "1.0.0"], Headings());

    [Then(@"^le CHANGELOG garde « (.*) » et ne dit plus « (.*) »$")]
    public void OnlyTheTeams(string kept, string gone)
    {
        Assert.Contains(kept, Read(Changelog), StringComparison.Ordinal);
        Assert.DoesNotContain(gone, Read(Changelog), StringComparison.Ordinal);
    }

    [Then(@"^la PR garde le projet et le CHANGELOG de l'équipe$")]
    public void ThePullRequestKeepsThem()
    {
        var written = Files();
        Assert.All([Project.File, Changelog, SdkManifestJson.Path], file => Assert.Equal(opened[file], written[file]));
    }

    [Then(@"^le manifeste déclare la version du projet et l'entrée du CHANGELOG, et rien d'autre, comme écrites par une régénération$")]
    public void TheManifestDeclares()
    {
        var files = JsonNode.Parse(Read(SdkManifestJson.Path))!["files"]!.AsArray();
        var declared = files.Where(file => file!["regeneration"] is not null).Select(file => (file!["path"]!.GetValue<string>(), file["owner"]!.GetValue<string>(), file["regeneration"]!.GetValue<string>()));
        Assert.Equal([(Project.File, "createdOnce", "version"), (Changelog, "createdOnce", "entry")], declared);
        string[] written = [Project.File, Changelog, SdkManifestJson.Path, Project.Contract];
        Assert.All(Files(), file => Assert.True(Project.IsGenerated(file.Key) || written.Contains(file.Key) || main[file.Key].SequenceEqual(file.Value), file.Key));
    }

    /// <summary>How the file of the project states this version.</summary>
    private string Stated(string version) => Project.Language.Stack switch
    {
        "java" => "<version>" + version + "</version>",
        "python" => "version = \"" + version + "\"",
        _ => "<Version>" + version + "</Version>",
    };

    private void AssertLineEndsKept(string file)
    {
        if (main.TryGetValue(file, out var before) && before.Contains((byte)'\r'))
        {
            Assert.DoesNotContain("\n", Read(file).Replace("\r\n", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
        }
    }

    private string EntryOf(string heading)
    {
        var text = Read(Changelog).ReplaceLineEndings("\n");
        var start = text.IndexOf("## " + heading + "\n", StringComparison.Ordinal);
        Assert.True(start >= 0, text);
        var end = text.IndexOf("\n## ", start, StringComparison.Ordinal);
        return end < 0 ? text[start..] : text[start..end];
    }

    private IEnumerable<string> Headings() => Read(Changelog).Split('\n').Where(line => line.StartsWith("## ", StringComparison.Ordinal)).Select(line => line[3..]);

    /// <summary>What the command line does, on the main branch: the plan, then what it writes.</summary>
    private async Task RegenerateAsync(string? proposed)
    {
        var copy = new SdkWorkingCopy(Clone, proposed);
        var plan = await new PlanSdkRegenerationUseCase(new SdkCheckoutFolder(Clone), instance, new InstalledKiota(), ClientGenerationModule.ReleasesOf(copy))
            .HandleAsync(new PlanSdkRegenerationQuery(new ApiName("acme-payments")), Token);
        await ClientGenerationModule.RegenerateAsync(plan, GenerateAsync, copy, Page, Token);
        announced = plan.Release?.Next?.Value;
    }

    /// <summary>The main branch again, as each run checks it out.</summary>
    private void Reset()
    {
        if (main.Count == 0 || !Directory.Exists(Proposed))
        {
            return;
        }

        Directory.Delete(Clone, recursive: true);
        foreach (var file in main)
        {
            Write(Clone, file.Key, file.Value);
        }
    }

    private void Edit(string file, string written, string edited)
    {
        var place = Path.Combine(Proposed, file);
        var text = File.ReadAllText(place);
        Assert.Contains(written, text, StringComparison.Ordinal);
        File.WriteAllText(place, text.Replace(written, edited, StringComparison.Ordinal));
    }

    private static void Write(string folder, string path, string content) => Write(folder, path, System.Text.Encoding.UTF8.GetBytes(content));

    private static void Write(string folder, string path, byte[] content)
    {
        var place = Path.Combine(folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(place)!);
        File.WriteAllBytes(place, content);
    }

    private string Read(string path) => File.ReadAllText(Path.Combine(Clone, path));

    private Dictionary<string, byte[]> Files(string? folder = null) => Directory.EnumerateFiles(folder ?? Clone, "*", SearchOption.AllDirectories)
        .ToDictionary(file => Path.GetRelativePath(folder ?? Clone, file).Replace('\\', '/'), File.ReadAllBytes);

    /// <summary>Kiota: the contract as code, its descriptions as documentation, and the address of its mock, which names its version.</summary>
    private static async Task GenerateAsync(ApiClientPlanViewModel generation, string repository, CancellationToken cancellationToken)
    {
        var generated = Directory.CreateDirectory(Path.Combine(repository, generation.Folder)).FullName;
        // A description is a comment, the address of the mock a line of its own: neither is a change of the code.
        var (extension, before, after, address) = generation.Language switch
        {
            "java" => (".java", "/**\n * ", "\n */\n    // ", "        requestAdapter.setBaseUrl(\"{0}\");"),
            "python" => (".py", "\"\"\"\n", "\n\"\"\"\n    # ", "            self.request_adapter.base_url = \"{0}\""),
            _ => (".cs", "/// ", "\n/// ", "    RequestAdapter.BaseUrl = \"{0}\";"),
        };
        var code = generation.Contract.Split('\n').Where(line => !line.Contains("version:", StringComparison.Ordinal))
            .Select(line => line.Contains("description:", StringComparison.Ordinal) ? before + line + after + line : line)
            .Append(address.Replace("{0}", "http://microcks.acme.internal/" + generation.Api.Version.Value, StringComparison.Ordinal));
        await File.WriteAllTextAsync(Path.Combine(generated, generation.ClassName + extension), string.Join('\n', code), cancellationToken);
    }

    private sealed class InstalledKiota : IInstalledClientGeneratorGateway
    {
        public Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken) => Task.FromResult<GeneratorVersion?>(new PinnedKiota().Generator().Version);
    }

    /// <summary>The instance: the contract in force, and the guides its portal shows.</summary>
    private sealed class Instance(string contract) : IImportedSdkContractsGateway
    {
        public SdkContract Contract { get; set; } = new(ApiIdentity.Of("acme-payments", "2.3.0"), contract);

        public IReadOnlyList<SdkGuidedChangeViewModel> Guides { get; set; } = [];

        /// <summary>The next version, from the one in force.</summary>
        public void Serves(string version, Func<string, string> changed)
        {
            var next = changed(Contract.Content);
            Assert.NotEqual(Contract.Content, next);
            Contract = new SdkContract(ApiIdentity.Of("acme-payments", version), next.Replace("\"" + Contract.Api.Version.Value + "\"", "\"" + version + "\"", StringComparison.Ordinal));
        }

        public Task<SdkContractViewModel> DescribedAsync(SdkTarget target, ContractReference? reference, CancellationToken cancellationToken) =>
            Task.FromResult(new SdkContractViewModel(target.Api.Value, Contract.Api.Version.Value, "payments-team/acme-payments-api", CommitOf(Contract.Content), "http://microcks.acme.internal") { Guides = Guides });

        /// <summary>Another commit for another text, as in git.</summary>
        private static string CommitOf(string text) => Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)))[..40];

        public Task<SdkContract> ContractAsync(SdkTarget target, SdkContractViewModel described, CancellationToken cancellationToken) => Task.FromResult(Contract);
    }
}
