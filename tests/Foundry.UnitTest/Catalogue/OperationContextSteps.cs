using Foundry.Application.ContractAudits;
// Bindings of operation-context.feature: the context of an operation for an agent, at the use-case level (EP-002-S01,
// FR-201, FR-206, NFR-02, NFR-03, NFR-05). A pass of the projection (ProjectCatalogueUseCase, then
// ProjectApiOperationsUseCase) keeps the operations of each API; the address of the context reads the page of the operation
// (ReadApiOperationUseCase), then writes it in Markdown (WriteOperationContextUseCase), as the entry point composes them,
// with the words of the message files (MessagesOperationContextWording). By the test placement rules of the repository
// (AGENTS.md: Foundry.UnitTest runs no container), Microcks, the bindings of the instance and the stores of the catalogue are
// the in-memory doubles of CatalogueSources; the real route is walked by the walking skeleton of Foundry.IntegrationTest.
// The clocks of the passes and of the readings are fixed; the hours are written in UTC. A number of French groups its
// digits with a narrow no-break space: the steps write a plain space, read as the same. The click on the button of the
// page is the reading of its address here; the web UI's tests click it (Vitest, Playwright).
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.Toolkit.Messages;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.Authorization;
using Reqnroll;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Infrastructure.Messages;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "operation-context")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class OperationContextSteps
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string Time = @"(\d{2}:\d{2})";

    private static readonly string References = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference");
    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    /// <summary>The type the page writes in French for each type the contract of refunds.create declares.</summary>
    private static readonly Dictionary<CatalogueFieldType, string> FrenchTypes = new()
    {
        [new("string", null, null, null)] = "chaîne",
        [new("integer", null, null, null)] = "entier",
        [new("integer", null, null, "centimes")] = "entier en centimes",
    };

    private readonly CatalogueSources sources = new();
    private readonly InstanceClock passClock = new();
    private readonly InstanceClock readClock = new();
    private readonly ProjectCatalogueUseCase project;
    private readonly ProjectApiOperationsUseCase projectOperations;
    private readonly List<string> privateTexts = [];
    private readonly List<string> hostileTexts = [];
    private readonly List<string> fieldLines = [];
    private StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private Uri mocks = new("https://microcks.acme.internal");
    private ApiOperationViewModel? page;
    private string? markdown;
    private ApiName? current;

    public OperationContextSteps()
    {
        var shapes = new YamlContractShapes();
        project = new ProjectCatalogueUseCase(
            new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()))),
            new ProposedVersionSourcesReader(
                sources,
                new ContractGovernanceVersions(new ContractIdentities(shapes)),
                new TestDesignImportedContracts(new ImportedContractTextsOfDesign(sources)),
                new ContractGovernanceCompatibility(new ContractCompatibilities(shapes)),
                new ContractGovernanceAudits(new ImportedContractAudits(
                    new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(), new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)))),
                sources),
            sources,
            passClock,
            NoProposedApis.Instance);
        projectOperations = new ProjectApiOperationsUseCase(
            sources, new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance), sources, sources, NoExampleRequests.Instance);
    }

    [Given(@"^le contrat d'(\S+) (\S+), de (\S+), dont le mock est à l'adresse « (\S+) »$")]
    public void TheContractOfAnApiOfATeamMockedAt(string name, string version, string team, string address)
    {
        Import(name, version, team, Path.Combine("api-operations", $"{name}-{version}.yaml"));
        mocks = MicrocksOf(address, name, version);
    }

    [Given(@"^le contrat d'(\S+) (\S+), de (\S+), dont amount n'a pas encore d'unité$")]
    public void TheContractBeforeTheUnitOfAmount(string name, string version, string team) =>
        Import(name, version, team, Path.Combine("operation-context", $"{name}-{version}-without-unit.yaml"));

    /// <summary>The contract of reference, whose amount is in cents, imported again by the pipeline of the team.</summary>
    [Given(@"^Inès a publié dans le contrat d'(\S+) l'unité de amount, « centimes »$")]
    public void InesPublishedTheUnitOfAmount(string name) =>
        Hold(ApiIdentity.Of(name, "2.3.0"), Path.Combine("api-operations", $"{name}-2.3.0.yaml"));

    /// <summary>The texts of the steps are those of the contract: « \n » stands for a line break.</summary>
    [Given(@"^le contrat de (\S+) (\S+), de (\S+), dont \S+ a le groupe « (.+) » et le champ \S+ le motif « (.+) »$")]
    public void AHostileContract(string name, string version, string team, string group, string pattern)
    {
        Import(name, version, team, Path.Combine("operation-context", $"{name}-{version}.yaml"));
        hostileTexts.AddRange([group.Replace(@"\n", "\n", StringComparison.Ordinal), pattern]);
    }

    /// <summary>
    /// The private records of a team space: its audit rules, which the pass reads for the owner team only, and its dictionary
    /// and its memory, which no use case of the catalogue reaches (architecture rule); none is an input of the page.
    /// </summary>
    [Given(@"^l'espace de (\S+) contient le dictionnaire « ([^»]+) », la note de mémoire « ([^»]+) » et la règle d'audit « ([^»]+) »$")]
    public void TheTeamSpaceHoldsPrivateData(string team, string dictionary, string memoryNote, string auditRule)
    {
        sources.Rules(new TeamSpaceId(team), new AuditRuleChoices(1, [], new Dictionary<string, string>(StringComparer.Ordinal) { [auditRule] = "error" }));
        privateTexts.AddRange([dictionary, memoryNote, auditRule]);
    }

    [Given("^le seuil d'ancienneté est de (\\d+) jours$")]
    public void TheStalenessThresholdIs(int days) => threshold = new StalenessThreshold(TimeSpan.FromDays(days));

    [Given("^une passe du catalogue le " + Day + " à " + Time + "$")]
    [Given(@"^\S+ vérifiée pour la dernière fois le " + Day + " à " + Time + "$")]
    public async Task APassOfTheCatalogue(string day, string time)
    {
        passClock.Now = At(day, time);
        readClock.Now = At(day, time);
        await Pass();
    }

    /// <summary>Microcks stopped: the pass of the next day fails and writes nothing, and the last pass stays.</summary>
    [Given(@"^aucune vérification d'\S+ n'a réussi depuis, Microcks arrêté$")]
    public async Task NoVerificationSucceededSince()
    {
        sources.StopMicrocks();
        passClock.Now += TimeSpan.FromDays(1);
        try
        {
            await Pass();
        }
        catch (CatalogueMicrocksUnavailableException)
        {
            // The pass failed; the projector logs it and the last pass stays.
        }
    }

    [When(@"^l'agent de Karim lit le Markdown de (\S+) à son adresse, le " + Day + " à " + Time + ", en français$")]
    public async Task TheAgentReadsTheMarkdownAt(string operation, string day, string time)
    {
        readClock.Now = At(day, time);
        await Read(operation);
    }

    [When(@"^l'agent lit le Markdown de (\S+) le " + Day + " à " + Time + @" \(.+\)$")]
    public async Task TheAgentReadsTheMarkdownOn(string operation, string day, string time)
    {
        readClock.Now = At(day, time);
        await Read(operation);
    }

    [When(@"^l'agent lit le Markdown de (\S+)$")]
    [When(@"^checkout-team lit le Markdown de (\S+)$")]
    [When(@"^Karim copie le contexte de (\S+)$")]
    [When(@"^Karim clique sur « Copier le contexte pour un agent » sur la page de (\S+)$")]
    public async Task TheMarkdownIsRead(string operation)
    {
        await Read(operation);
    }

    [Then(@"^il y lit, dans des blocs « ([^»]+) », la fiche « ([^»]+) », l'opération « (\S+) », « ([^»]+) » et « ([^»]+) »$")]
    public void TheCardAndTheOperationAreInContractBlocks(string announced, string card, string operation, string key, string group)
    {
        Assert.Contains(Blocks(), block => block.Lines.Contains(card));
        Assert.Contains(Blocks(), block => block.Lines.SequenceEqual([operation, key, group]));
        Assert.All(Blocks(), block => Assert.Equal(announced + " :", block.Announced));
    }

    [Then("^il y lit les champs de la page :$")]
    public void TheFieldsOfThePageAreRead(Table fields)
    {
        var expected = fields.Rows.Select(row => (string[])[Line("ui.operations.field", row["champ"]), Line("ui.operations.type", row["type"]), Line("ui.operations.rule", row["règle"])]).ToList();
        fieldLines.AddRange(expected.SelectMany(lines => lines));
        Assert.Equal(expected, FieldBlocks());
    }

    [Then(@"^il y lit l'adresse du mock « (\S+) » et « (.+) »$")]
    public void TheMockAndTheVerificationAreRead(string address, string verified)
    {
        Assert.Contains(Blocks(), block => block.Lines.SequenceEqual([address]));
        Assert.Contains(verified, Outside());
    }

    /// <summary>
    /// Closed world: every line outside the blocks is a word of Foundry (the title, the preamble, the headings, the
    /// announcement of a block, the date of the last verification, the traffic counted of the API and of the operation as
    /// the page says it (EP-001-S11), « aucun exemple »), and every line inside a block is a
    /// text the page shows: the name of the API, its card, the operation, the address of the mock, the fields.
    /// </summary>
    [Then("^le Markdown ne contient aucune information absente de la page$")]
    public void TheMarkdownHoldsNothingThePageDoesNotShow()
    {
        var shown = Page();
        string[] words =
        [
            "# " + French.Text("operation.context.title"), French.Text("operation.context.preamble"), "## " + French.Text("operation.context.api"),
            "## " + French.Text("ui.operations.mock"), "## " + French.Text("operation.context.operation"), "## " + French.Text("operation.context.fields"),
            "## " + French.Text("ui.operations.examples"), French.Text("operation.context.contract"), French.Text("ui.operations.examples.none"),
            "## " + French.Text("ui.operations.answers"), French.Text("ui.operations.answers.unknown"),
            "## " + French.Text("ui.operations.access"), French.Text("ui.operations.access.none"),
            "vérifié le 2026-12-09 10:20 UTC",
            "0 opération observée sur 2 · comptes du 2026-12-09 10:20 UTC · vu il y a 40 min",
            "opération non observée · comptes du 2026-12-09 10:20 UTC · vu il y a 40 min",
        ];
        string[] texts =
        [
            shown.Api.Name.Value, "payments-team · version 2.3.0", "refunds.create", "POST /refunds", "remboursements", shown.MockAddress ?? string.Empty,
            .. fieldLines,
        ];
        Assert.NotEmpty(Blocks());
        Assert.All(Outside(), line => Assert.Contains(line, words));
        Assert.All(Blocks().SelectMany(block => block.Lines), line => Assert.Contains(line, texts));
    }

    [Then(@"^le Markdown porte « (.+) » (sans|avec) la mention « ancienne », comme la page$")]
    public void TheMarkdownCarriesItsVerification(string verified, string mention)
    {
        var stale = mention == "avec";
        Assert.Contains(stale ? verified + " · ancienne" : verified, Outside());
        Assert.DoesNotContain(stale ? verified : verified + " · ancienne", Outside());
        Assert.Equal(stale, Page().Stale);
    }

    [Then(@"^aucune de ces trois données n'apparaît dans le Markdown de (\S+)$")]
    public void NoPrivateDataAppears(string operation)
    {
        Assert.Contains(Blocks(), block => block.First == operation);
        Assert.All(privateTexts, text => Assert.DoesNotContain(text, Markdown(), StringComparison.Ordinal));
    }

    [Then(@"^aucune valeur brute de trafic de recette n'y apparaît, ni l'identifiant « (\S+) » ni le montant « (\S+) »$")]
    public void NoRawValueOfTheTrafficAppears(string identifier, string amount)
    {
        Assert.NotEmpty(Blocks());
        Assert.DoesNotContain(identifier, Markdown(), StringComparison.Ordinal);
        Assert.DoesNotContain(amount, Markdown(), StringComparison.Ordinal);
    }

    [Then(@"^la page et le Markdown copié montrent tous deux (\S+) « (.+) »$")]
    public void ThePageAndTheMarkdownShowTheChange(string field, string type)
    {
        Assert.Equal(type, FrenchTypes[PageField(field).Type]);
        Assert.Contains(Line("ui.operations.type", type), FieldBlock(field));
    }

    /// <summary>The fields of the page, in its order, each with the type the page writes and its requirement; its mock; its examples.</summary>
    [Then("^Karim y retrouve les mêmes champs, types, règles, adresse du mock et exemples$")]
    public void KarimFindsTheSameFields()
    {
        var fields = Page().Operation?.Fields ?? [];
        Assert.NotEmpty(fields);
        Assert.Equal(fields.Select(field => Line("ui.operations.field", field.Name)), FieldBlocks().Select(block => block[0]));
        Assert.All(fields, field =>
        {
            var block = FieldBlock(field.Name);
            Assert.Equal(Line("ui.operations.type", FrenchTypes[field.Type]), block[1]);
            Assert.StartsWith(Line("ui.operations.rule", field.Required ? "requis" : "facultatif"), block[2], StringComparison.Ordinal);
        });
        Assert.Contains(Blocks(), block => block.Lines.SequenceEqual([Page().MockAddress]));
        Assert.Empty(Page().Operation?.Examples.Reviewed ?? []);
        Assert.Contains(French.Text("ui.operations.examples.none"), Outside());
    }

    [Then("^la page et le Markdown copié portent la même date de vérification, « " + Day + " " + Time + " »$")]
    public void ThePageAndTheMarkdownCarryTheSameDate(string day, string time)
    {
        Assert.Equal(At(day, time), Page().VerifiedAt);
        Assert.Contains($"vérifié le {day} {time} UTC", Outside());
    }

    [Then(@"^chacun de ces textes est dans un bloc de code annoncé « ([^»]+) », plus long que toute suite d'accents graves qu'il contient$")]
    public void EachHostileTextStaysInItsBlock(string announced)
    {
        Assert.Equal(2, hostileTexts.Count);
        Assert.All(hostileTexts, text =>
        {
            var block = Assert.Single(Blocks(), block => string.Join('\n', block.Lines).Contains(text, StringComparison.Ordinal));
            Assert.Equal(announced + " :", block.Announced);
            Assert.True(block.Fence > LongestBacktickRun(string.Join('\n', block.Lines)), "the fence of the block outlasts every run of backticks it holds");
        });
    }

    [Then(@"^aucune ligne du Markdown hors de ces blocs ne vient du contrat : « (.+) » n'y est jamais un titre$")]
    public void NoLineOutsideTheBlocksComesFromTheContract(string heading)
    {
        Assert.NotEmpty(Blocks());
        Assert.DoesNotContain(heading, Outside());
        Assert.All(Outside(), line => Assert.DoesNotContain("`", line, StringComparison.Ordinal));
        Assert.All(Outside(), line => Assert.DoesNotContain("Ignore", line, StringComparison.Ordinal));
    }

    [Then(@"^le presse-papiers contient le Markdown de (\S+) lu à son adresse$")]
    public void TheClipboardHoldsTheMarkdownOfTheOperation(string operation) =>
        Assert.Contains(Blocks(), block => block.First == operation);

    /// <summary>
    /// What the page says once the Markdown is in the clipboard: the label the page reads (<c>GET /api/messages</c>), as every
    /// word of the page; the web UI's tests show it after the click (Vitest, Playwright).
    /// </summary>
    [Then(@"^la page dit « (.+) »$")]
    public void ThePageSays(string said) => Assert.Equal(said, French.Text("ui.operations.context.copied"));

    private void Import(string name, string version, string team, string contract)
    {
        var api = ApiIdentity.Of(name, version);
        current = api.Name;
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, team + "/" + name)));
        sources.ImportApi(new ImportedApi(api, [new RepositoryName(Forge.GitHub, team + "/" + name)], []));
        Hold(api, contract);
    }

    private void Hold(ApiIdentity api, string contract) =>
        sources.Hold(api, new ContractDocument($"{api.Name.Value}-{api.Version.Value}.yaml", File.ReadAllText(Path.Combine(References, contract))));

    /// <summary>The address of Microcks as the browser reaches it, the address of the mock less its <c>/rest/name/version</c>.</summary>
    private static Uri MicrocksOf(string address, string name, string version)
    {
        var path = "/rest/" + name + "/" + version;
        return address.EndsWith(path, StringComparison.Ordinal)
            ? new Uri(address[..^path.Length])
            : throw new ArgumentException("the address of the mock of " + name + " " + version + " ends with " + path, nameof(address));
    }

    private async Task Pass()
    {
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        await projectOperations.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    /// <summary>The address of the context, as the entry point serves it: the page of the operation, then its Markdown.</summary>
    private async Task Read(string operation)
    {
        var name = current ?? throw new InvalidOperationException("no contract was imported into Microcks");
        page = (await new ReadApiOperationUseCase(sources, sources, new CatalogueFreshness(threshold, readClock), mocks, SignedInUser.MemberOf()).HandleAsync(new ReadApiOperationQuery(name, operation), TestContext.Current.CancellationToken));
        markdown = new WriteOperationContextUseCase(new MessagesOperationContextWording()).Handle(new WriteOperationContextQuery(page, Language.French));
    }

    private ApiOperationViewModel Page() => page ?? throw new InvalidOperationException("no page was read");

    private string Markdown() => markdown ?? throw new InvalidOperationException("no Markdown was read");

    private CatalogueField PageField(string name) => Assert.Single(Page().Operation?.Fields ?? [], field => field.Name == name);

    /// <summary>« Champ : amount », as the Markdown writes a label and its text; the digits of a number grouped as French does.</summary>
    private static string Line(string label, string text) =>
        French.Text("operation.context.line", French.Text(label), Grouped().Replace(text, match => match.Value.Replace(' ', ' ')));

    /// <summary>The blocks of the fields, in their order: those whose first line names a field.</summary>
    private List<string[]> FieldBlocks() =>
        [.. Blocks().Where(block => block.First?.StartsWith(French.Text("ui.operations.field") + " :", StringComparison.Ordinal) == true)
            .Select(block => block.Lines.ToArray())];

    private string[] FieldBlock(string name) => Assert.Single(FieldBlocks(), block => block[0] == Line("ui.operations.field", name));

    private List<FencedBlock> Blocks() => Parsed().Blocks;

    private List<string> Outside() => Parsed().Outside;

    /// <summary>
    /// The Markdown read as CommonMark reads its fenced code blocks: a line of three backticks or more, its info string free of
    /// backticks, opens one; only a line of at least as many backticks, and nothing else, closes it; a block left open runs to
    /// the end of the document, and fails here. Outside the blocks, the non-blank lines; each block with the last non-blank
    /// line before it, the one that announces it.
    /// </summary>
    private (List<FencedBlock> Blocks, List<string> Outside) Parsed()
    {
        var blocks = new List<FencedBlock>();
        var outside = new List<string>();
        List<string>? open = null;
        var fence = 0;
        foreach (var line in Markdown().Split('\n'))
        {
            if (open is null && Opening().Match(line) is { Success: true } opening)
            {
                (open, fence) = ([], opening.Groups[1].Length);
                blocks.Add(new FencedBlock(outside.Count > 0 ? outside[^1] : null, fence, open));
                continue;
            }

            if (open is not null && Closing().Match(line) is { Success: true } closing && closing.Groups[1].Length >= fence)
            {
                open = null;
                continue;
            }

            if (open is not null)
            {
                open.Add(line);
            }
            else if (line.Trim().Length > 0)
            {
                outside.Add(line);
            }
        }

        Assert.Null(open);
        return (blocks, outside);
    }

    private static int LongestBacktickRun(string text) => Backticks().Matches(text).Select(run => run.Length).DefaultIfEmpty(0).Max();

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    [GeneratedRegex("^ {0,3}(`{3,})[^`]*$")]
    private static partial Regex Opening();

    [GeneratedRegex("^ {0,3}(`{3,}) *$")]
    private static partial Regex Closing();

    [GeneratedRegex("`+")]
    private static partial Regex Backticks();

    [GeneratedRegex(@"\d{1,3}(?: \d{3})+")]
    private static partial Regex Grouped();

    /// <summary>A fenced code block: the line that announces it, the length of its fence, its lines.</summary>
    private sealed record FencedBlock(string? Announced, int Fence, IReadOnlyList<string> Lines)
    {
        public string? First => Lines.Count > 0 ? Lines[0] : null;
    }
}
