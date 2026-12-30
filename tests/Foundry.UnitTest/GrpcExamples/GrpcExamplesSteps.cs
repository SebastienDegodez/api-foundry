// Bindings of grpc-examples.feature: the generation enters through ProposeContractExamplesUseCase, the review and the
// delivery through the use cases of the review, with the reader, the writer, the checks and the corrector of production;
// the pipeline through GeneratePipelineExamplesUseCase. That Microcks imports the delivered file and answers its examples is
// proven by the integration tests, on a real Microcks. Scenario names start with their number (S1_…S23_).
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.PipelineGeneration;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.ApiMetadata;
using Foundry.Infrastructure.Archive;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.ExampleCorrection;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Plugin;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Rejections;
using Foundry.Toolkit.Messages;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveredExamples;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.GitHubRepositories;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.PipelineGeneration;
using Foundry.UnitTest.Proposal;
using Foundry.UnitTest.TeamContext;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.GrpcExamples;

[Binding]
[Scope(Tag = "grpc-examples")]
public sealed partial class GrpcExamplesSteps
{
    private const string CreateRefund = "CreateRefund";
    private const string Nominal = "nominal";
    private const string NeedsDispatcher = "MockNeedsDispatcher";
    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId Proposal = new("proposal-grpc");
    private static readonly Reviewer Ines = new("Inès");

    private static readonly RepositoryBranch Base = new(new RepositoryName(Forge.GitHub, "acme/refund-service"), new BranchName("main"));

    private readonly InMemoryTeamFolder team = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryPullRequestForge forge = new();
    private readonly InMemoryDecisionJournal decisions = new();
    private readonly InMemoryDeliveredExamplesJournal delivered = new();
    private readonly IDeliverySources deliveries = DeliveryGates.Sources(new YamlRejectionFilter(), new ParsedDeliveryChecks());
    private readonly GeneratedContractReader reader = new(new OpenApiContractReader());

    private ContractDocument contract = RefundProto.File();
    private ProposedExamples? generated;
    private PipelineExamples? piped;
    private ApiMetadataFolder folder = new([]);
    private ConformanceFindings? findings;
    private ContractOverviewViewModel? overview;
    private Exception? refusal;

    [Given("le fichier .proto de « RefundService », dont la méthode « CreateRefund » prend une raison")]
    public void TheFile() => team.Configure(Payments, "4211");

    [Given(@"^le dictionnaire de l'équipe donne la ville « ([^»]+) »$")]
    public void TheDictionary(string city) => team.AddDictionary(Payments, "city.csv", "city", [city]);

    [Given(@"^le dictionnaire de l'équipe donne la devise « ([^»]+) »$")]
    public void TheMotto(string motto) => team.AddDictionary(Payments, "motto.csv", "motto", [motto]);

    [Given(@"^le service a aussi la méthode « ([^»]+) »$")]
    public void AnotherMethod(string method) => contract = RefundProto.File(methods: Before(method) + ";", types: method[Before(method).Length..]);

    [Given(@"^le message envoyé porte aussi « ([^»]+) »$")]
    public void AnotherField(string field) => contract = RefundProto.File(fields: Before(field), types: field[Before(field).Length..]);

    /// <summary>What a scenario writes before the messages it declares besides.</summary>
    private static string Before(string written) => written.Split(" message ")[0];

    [Given("le fichier est écrit en proto2, où chaque champ est obligatoire")]
    public void InProto2() => contract = RefundProto.File(syntax: "proto2", label: "required");

    [Given(@"^le service a aussi une méthode « Many » dont l'énumération a (\d+) valeurs$")]
    public void Many(int values) => contract = RefundProto.File(
        "rpc Many (Chosen) returns (Chosen);",
        "message Chosen { Choice choice = 1; } enum Choice { " + string.Concat(Enumerable.Range(0, values).Select(number => $"V{number} = {number}; ")) + "}");

    [Given(@"^le dossier de l'API fixe déjà le dispatcher de « ([^»]+) »$")]
    public void TheFolderFixes(string operation) => folder = new ApiMetadataFolder([new FixedDispatcher(new OperationKey(operation), "refund.metadata.yaml")]);

    [Given("le service n'échange que des flux")]
    public void OnlyStreams() => contract = new ContractDocument(contract.Name, contract.Content.Replace("returns (Refund)", "returns (stream Refund)", StringComparison.Ordinal));

    [Given(@"^le fichier (ne déclare aucun service|déclare un second service|déclare un service vide|n'a pas de package|ne se lit pas)$")]
    public void Unnamed(string how) => contract = how switch
    {
        "ne déclare aucun service" => new ContractDocument(contract.Name, "syntax = \"proto3\"; package acme.payments.v1; message Refund { string city = 1; }"),
        "déclare un second service" => RefundProto.File(types: "service Other { rpc Pay (Refund) returns (Refund); }"),
        "déclare un service vide" => new ContractDocument(contract.Name, "syntax = \"proto3\"; package acme.payments.v1; service RefundService { }"),
        "n'a pas de package" => new ContractDocument(contract.Name, contract.Content.Replace("package acme.payments.v1;", string.Empty, StringComparison.Ordinal)),
        _ => new ContractDocument(contract.Name, contract.Content + "message {"),
    };

    [When("Inès génère les exemples du fichier")]
    public Task InesGenerates() => AttemptAsync(async () =>
    {
        generated = await ProposedAsync([]);
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(generated.ToSubmission(), Token);
    });

    [When(@"^Inès demande la technique « ([^»]+) » pour le fichier$")]
    public Task InesAsksFor(string technique) => AttemptAsync(async () => generated = await ProposedAsync([Technique.WithText(technique)]));

    [When("le pipeline génère les exemples du même fichier")]
    public Task ThePipelineGenerates() => AttemptAsync(async () =>
        piped = await new GeneratePipelineExamplesUseCase(
                new ExampleGenerationReads(Settings(), reader, new YamlApiExamplesWriter(), new SeededDrawSource(), Catalog()),
                new YamlApiMetadataWriter(), new HeldMetadataFolder(folder), Contributor.OfTheTeam)
            .GenerateAsync(new GenerateExamplesQuery("proposal-pipeline", Payments, contract), Token));

    [When("Inès charge le fichier")]
    public Task InesLoads() =>
        AttemptAsync(async () => overview = await new InspectContractUseCase(reader).HandleAsync(new InspectContractQuery(contract), Token));

    [When(@"^elle corrige « ([^»]+) » en « ([^»]+) » dans « ([^»]+) » de « ([^»]+) »$")]
    public Task SheCorrects(string path, string value, string example, string operation) => AttemptAsync(async () =>
        await new CorrectItemUseCase(proposals.ToChange(), proposals, decisions,
                new CorrectionSourcesDouble(new FixedDecisionClock(), new ExampleEditing(new ContractValueConformance(), new YamlExampleCorrector())), new CorrectionEvents())
            .HandleAsync(new CorrectItemCommand(Proposal, Payments, Key(operation, example), Ines, new Correction(path, value)), Token));

    [When(@"^elle vérifie la valeur « ([^»]*?) ?» pour « ([^»]+) » dans « ([^»]+) » de « ([^»]+) »$")]
    public Task SheTypes(string value, string path, string example, string operation) => AttemptAsync(async () =>
        findings = await new ValidateEditedValueUseCase(proposals, new ContractValueConformance(), Contributor.OfTheTeam)
            .HandleAsync(new ValidateEditedValueQuery(Proposal, Payments, Key(operation, example), new ValueEdit(path, value)), Token));

    [When(@"^elle refuse « ([^»]+) » de « ([^»]+) »$")]
    public Task SheRejects(string example, string operation) => AttemptAsync(async () =>
        await new RejectItemUseCase(proposals.ToChange(), proposals, decisions, new FixedDecisionClock())
            .HandleAsync(new RejectItemCommand(Proposal, Payments, Key(operation, example), Ines, new DecisionReason("raison peu demandée")), Token));

    [When("elle accepte les autres exemples")]
    public Task SheAcceptsTheOthers() => AttemptAsync(async () =>
    {
        foreach (var item in (await ReviewAsync()).Items.Where(item => item.Decision == Decision.Pending))
        {
            await new AcceptItemUseCase(proposals.ToChange(), proposals, decisions, new FixedDecisionClock())
                .HandleAsync(new AcceptItemCommand(Proposal, Payments, item.Key, Ines), Token);
        }
    });

    [When("elle ouvre la pull request")]
    public Task SheOpensThePullRequest() => AttemptAsync(async () =>
    {
        forge.Pushes(DeliveredExamplesForge.Pushed);
        await TraceDoubles.OpenPullRequest(proposals, proposals, deliveries, forge,
                AdminBindings.DeclaredAndBound(AdminBindings.Settings(_ => new AllowedRepositories([Base.Repository]))),
                new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings())),
                TraceDoubles.Journals(decisions, delivered, new FixedDecisionClock(), statuses: new ApiExamplesStatuses()))
            .HandleAsync(new OpenPullRequestCommand(Proposal, Payments, Base, Ines), Token);
    });

    [Then(@"^« ([^»]+) » a les exemples :$")]
    public void TheMethodHas(string operation, Table expected)
    {
        var items = Of(operation);
        Assert.Equal(expected.Rows.Select(row => (row["exemple"], row["technique"])), items.Select(item => (item.ItemName, item.Technique)));
        Assert.All(expected.Rows, row => Assert.Equal(row["reason"], Text(Exchange(operation, row["exemple"])["request"]["body"]["reason"])));
    }

    [Then(@"^la raison des exemples par valeur vient de « ([^»]+) »$")]
    public void EachValueComesFromTheTechnique(string origin) => Assert.All(
        Of(CreateRefund).Where(item => item.ItemName != Nominal), item => Assert.Equal(origin, Value(item, "request.body.reason").Origin));

    [Then(@"^la ville de la réponse, « ([^»]+) », vient du dictionnaire$")]
    public void TheCityComesFromTheDictionary(string city)
    {
        var given = Value(Of(CreateRefund)[0], "response.body.city");
        Assert.Equal("\"" + city + "\"", given.Value);
        Assert.StartsWith("dictionary ", given.Origin, StringComparison.Ordinal);
    }

    [Then("chaque valeur de chaque exemple dit son origine")]
    public void EveryValueHasItsOrigin() => Assert.All(Generated().Items, item =>
    {
        Assert.NotEmpty(item.Values);
        Assert.All(item.Values, value => Assert.NotEmpty(value.Origin));
    });

    [Then("aucun dictionnaire n'est dit sans champ")]
    public void EveryDictionaryIsUsed() => Assert.Empty(Generated().Notes);

    [Then(@"^le fichier APIExamples porte le nom « ([^»]+) », la version « ([^»]+) » et la seule opération « ([^»]+) »$")]
    public void TheFileIsOfTheService(string name, string version, string operation)
    {
        var root = Root(Generated().Files.Single());
        Assert.Equal((name, version), (Text(root["metadata"]["name"]), Text(root["metadata"]["version"])));
        Assert.Equal([operation], Members(root["operations"]));
    }

    [Then(@"^aucun exemple n'est produit pour « ([^»]+) »$")]
    public void NoExampleFor(string operation) => Assert.Empty(Of(operation));

    [Then(@"^l'écran en donne la raison « ([^»]+) »$")]
    public void TheScreenSays(string text) => Assert.Contains(text, Generated().Uncovered.Select(gap => French.Text("gap." + gap.Reason)));

    [Then(@"^le rapport donne la raison « ([^»]+) » pour « ([^»]+) »$")]
    public void TheReportSays(string reason, string operation) => Assert.Contains(reason, ReasonsOf(operation));

    [Then(@"^le rapport n'annonce aucune valeur invalide laissée de côté pour « ([^»]+) »$")]
    public void NoInvalidValueIsLeftOut(string method) =>
        Assert.DoesNotContain("no-error-response", ReasonsOf(method));

    [Then(@"^il dit la technique de chaque exemple écarté de « ([^»]+) » : « ([^»]+) »$")]
    public void TheReportSaysTheTechniques(string operation, string techniques) => Assert.Equal(
        techniques, string.Join(", ", Generated().Uncovered.Where(gap => gap.Operation.Value == operation && gap.Reason == "answer-read-by-microcks").Select(gap => gap.Technique)));

    [Then(@"^« ([^»]+) » garde ses (\d+) exemples$")]
    public void ItKeepsItsExamples(string operation, int count) => Assert.Equal(count, Of(operation).Count);

    [Then(@"^la demande nominale écrit « ([^»]+) » comme « (.+) »$")]
    public void ItIsWritten(string field, string form) => Assert.Matches("^(?:" + form.Replace("\\|", "|", StringComparison.Ordinal) + ")$", Json(Sent()[field]));

    [Then(@"^la demande nominale ne porte pas « ([^»]+) »$")]
    public void ItLeaves(string field)
    {
        Assert.Contains("reason", Members(Sent()));
        Assert.DoesNotContain(field, Members(Sent()));
    }

    [Then("aucun contrôle ne signale les exemples")]
    public async Task NoFinding() => Assert.All((await VerdictAsync()).Checks, check => Assert.Empty(check.Findings));

    [Then(@"^la valeur « ([^»]+) » est signalée à compléter$")]
    public async Task TheValueIsToComplete(string path) =>
        Assert.Contains((path, "RequiredValueToComplete"), (await ReviewAsync()).Items[0].Notes.Select(note => (note.Path, note.Reason)));

    [Then("rien n'est signalé à compléter")]
    public async Task NothingToComplete() => Assert.DoesNotContain("RequiredValueToComplete", (await ReviewAsync()).Items.SelectMany(item => item.Notes).Select(note => note.Reason));

    [Then(@"^Foundry répond « ([^»]+) », en précisant « ([^»]*?) ?»$")]
    public void FoundryAnswers(string reason, string detail)
    {
        Assert.Null(refusal);
        Assert.Equal([(reason, detail)], findings!.Findings.Select(finding => (finding.Reason.ToString(), finding.Detail.Allowed.Value)));
    }

    [Then("Foundry ne signale rien")]
    public void FoundrySaysNothing()
    {
        Assert.NotEmpty(Of(CreateRefund));
        Assert.Empty(findings!.Findings);
    }

    [Then("la revue annonce les exemples d'un service gRPC")]
    public async Task TheReviewIsOfGrpc() => Assert.Equal(ContractProtocol.Grpc, (await ReviewAsync()).Protocol);

    [Then("les contrôles de la livraison sont passés")]
    public async Task TheChecksPass()
    {
        await NoFinding();
        Assert.True((await VerdictAsync()).Deliverable);
    }

    [Then("la pull request porte un seul fichier APIExamples")]
    public void OneFile() => Assert.Equal("examples/acme.payments.v1.refundservice-v1.examples.yaml", Delivered().Path);

    [Then(@"^le fichier livré donne la ville « ([^»]+) » à « ([^»]+) » de « ([^»]+) »$")]
    public void TheDeliveredFileGives(string city, string example, string operation) =>
        Assert.Equal(city, Text(Root(Delivered())["operations"][operation][example]["response"]["body"]["city"]));

    [Then(@"^le fichier livré ne garde pas « ([^»]+) » de « ([^»]+) »$")]
    public void TheDeliveredFileLeaves(string example, string operation)
    {
        var kept = Members(Root(Delivered())["operations"][operation]).ToList();
        Assert.Equal(2, kept.Count);
        Assert.DoesNotContain(example, kept);
    }

    [Then("l'archive ZIP porte le même fichier")]
    public async Task TheArchiveHoldsTheSame()
    {
        var archive = await new DownloadExamplesArchiveUseCase(proposals, new ZipArchiveWriter(), Contributor.OfTheTeam)
            .HandleAsync(new DownloadExamplesArchiveQuery(Proposal, Payments), Token);
        using var zip = new System.IO.Compression.ZipArchive(new MemoryStream(archive.Content.ToArray()));
        using var entry = new StreamReader(zip.Entries.Single(found => found.FullName == Delivered().Path).Open(), Encoding.UTF8);
        Assert.Equal(Delivered().Content, await entry.ReadToEndAsync(Token));
    }

    [Then("le pipeline produit les mêmes exemples, octet pour octet")]
    public void TheSameExamples() => Assert.Equal(Generated().Files.Single(), piped!.Draft.Files[0]);

    [Then("il garde ce dispatcher et n'en écrit aucun")]
    public void TheDispatcherIsKept()
    {
        Assert.Single(piped!.Draft.Files);
        Assert.Equal(["CreateRefund"], piped.Dispatchers.Fixed.Select(kept => kept.Operation));
    }

    [Then(@"^il écrit pour « ([^»]+) » le dispatcher « ([^»]+) », avec le script :$")]
    public void TheScript(string operation, string kind, string script)
    {
        var dispatcher = Root(piped!.Draft.Files[1])["operations"][operation];
        Assert.Equal(kind, Text(dispatcher["dispatcher"]));
        Assert.Equal(script, Text(dispatcher["dispatcherRules"]), ignoreLineEndingDifferences: true);
    }

    [Then(@"^il écrit pour « ([^»]+) » le dispatcher « ([^»]+) », avec la règle :$")]
    public void TheDispatcher(string operation, string kind, string rule)
    {
        var operations = Root(piped!.Draft.Files[1])["operations"];
        Assert.Equal([operation], Members(operations));
        Assert.Equal(kind, Text(operations[operation]["dispatcher"]));
        Assert.Equal(rule, Spaces().Replace(Text(operations[operation]["dispatcherRules"])!, "$1"));
    }

    [Then(@"^la génération est refusée par « (.+) »$")]
    public void TheTechniqueIsRefused(string text) =>
        Assert.Equal(text, French.Text(TechniqueNotForGrpcException.Reason, Assert.IsType<TechniqueNotForGrpcException>(refusal).Technique));

    [Then(@"^« ([^»]+) » a (\d+) exemples, tous de cette technique$")]
    public void OnlyThatTechnique(string operation, int count) => Assert.Equal(Enumerable.Repeat("equivalence-partitions", count), Of(operation).Select(item => item.Technique));

    [Then(@"^la revue (prévient|ne prévient pas) pour « ([^»]+) » que le mock a besoin d'un dispatcher$")]
    public async Task TheReviewWarns(string warns, string operation)
    {
        Assert.NotEmpty(Of(operation));
        Assert.Equal(warns == "prévient" ? [NeedsDispatcher] : [], (await ReviewAsync()).Notices.Where(notice => notice.Operation.Value == operation).Select(notice => notice.Reason));
        Assert.Contains("« foundry generate » écrit aussi le dispatcher", French.Text(NeedsDispatcher), StringComparison.Ordinal);
    }

    [Then(@"^la livraison est bloquée pour « ([^»]+) » de « ([^»]+) », avec la cause « ([^»]+) »$")]
    public async Task TheDeliveryIsBlocked(string example, string operation, string cause)
    {
        var verdict = await VerdictAsync();
        Assert.False(verdict.Deliverable);
        Assert.Equal([(cause, operation + " " + example, "response")], verdict.Checks.SelectMany(check => check.Findings).Select(finding => (finding.Reason, finding.Path, finding.Detail)));
    }

    [Then(@"^(\d+) exemples par valeur sont proposés$")]
    public void AsMany(int count) => Assert.Equal(count, Generated().Items.Count(item => item.Technique == "equivalence-partitions"));

    [Then(@"^le rapport (annonce|n'annonce pas) des exemples laissés de côté pour « ([^»]+) »$")]
    public void TheReportSaysWhatIsLeft(string says, string operation) => Assert.Equal(says == "annonce", ReasonsOf(operation).Contains("too-many-examples"));

    [Then(@"^Foundry annonce le service gRPC « ([^»]+) », version « ([^»]+) », avec les méthodes « ([^»]+) »$")]
    public void ItIsGrpc(string name, string version, string methods)
    {
        Assert.Null(refusal);
        Assert.Equal((ContractKind.Grpc, name, version), (overview!.Kind, overview.ApiName, overview.ApiVersion));
        Assert.Equal(methods.Split(", "), overview.Operations.Select(key => key.Value));
    }

    [Then(@"^le fichier est refusé par « (.+) »$")]
    public void TheFileIsRefused(string text)
    {
        Assert.IsType<ContractNotSupportedException>(refusal);
        Assert.Contains(text, French.Text(ContractNotSupportedException.Reason), StringComparison.Ordinal);
    }

    [SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
    [Then(@"^l'écran « Générer » dit d'un service gRPC : « (.+) »$")]
    public void TheScreenSaysWhereItComesFrom(string text) => Assert.Equal(text, French.Text("ui.generate.grpc.origin"));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>What a person does, unless an earlier step was refused: the scenario then fails on what it expects, with that refusal.</summary>
    private async Task AttemptAsync(Func<Task> step) => refusal ??= await Record.ExceptionAsync(step);

    private ValueTask<ProposedExamples> ProposedAsync(IReadOnlyList<Technique> techniques) =>
        ContractExampleProposals.Of(Settings(), reader, new YamlApiExamplesWriter(), Catalog(), new SeededDrawSource())
            .HandleAsync(new GenerateExamplesQuery(Proposal.Value, Payments, contract, techniques), Token);

    private async Task<ProposalReviewViewModel> ReviewAsync()
    {
        Assert.Null(refusal);
        return await RetrieveProposalUseCase
            .WithAcceptance(proposals, ITeamAcceptanceRules.Denied, Contributor.OfTheTeam, new ParsedContractProtocols())
            .HandleAsync(new RetrieveProposalQuery(Proposal, Payments), Token);
    }

    private async Task<DeliveryVerdict> VerdictAsync()
    {
        Assert.Null(refusal);
        return await new CheckDeliveryUseCase(proposals, deliveries, Contributor.OfTheTeam).HandleAsync(new CheckDeliveryQuery(Proposal.Value, Payments), Token);
    }

    private TeamGenerationSettings Settings() => new(new TeamSpaceSettings(team, new NoTeamAiChoices()));

    private static AlgorithmCatalog Catalog() => AlgorithmCatalog.Of(new RegisteredAlgorithmDeclarations().Declared());

    private static ReviewItemKey Key(string operation, string example) => new(new OperationKey(operation), new ItemName(example));

    private ProposedExamples Generated()
    {
        Assert.Null(refusal);
        Assert.NotNull(generated);
        return generated;
    }

    private List<ReviewItemDraft> Of(string operation) => [.. Generated().Items.Where(item => item.Operation.Value == operation)];

    private IEnumerable<string> ReasonsOf(string operation) => Generated().Uncovered.Where(gap => gap.Operation.Value == operation).Select(gap => gap.Reason);

    private static ValueDraft Value(ReviewItemDraft item, string path) => Assert.Single(item.Values, value => value.Path == path);

    private SubmittedFile Delivered()
    {
        Assert.Null(refusal);
        var file = Assert.Single(Assert.Single(forge.Opened()).Files());
        return new SubmittedFile(file.Path, file.Content);
    }

    private YamlNode Exchange(string operation, string example) => Root(Generated().Files.Single())["operations"][operation][example];

    private YamlNode Sent() => Exchange(CreateRefund, Nominal)["request"]["body"];

    private static YamlNode Root(SubmittedFile file)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(file.Content));
        return stream.Documents[0].RootNode;
    }

    private static IEnumerable<string?> Members(YamlNode node) => ((YamlMappingNode)node).Children.Keys.Select(Text);

    private static string? Text(YamlNode node) => ((YamlScalarNode)node).Value;

    /// <summary>The value as Microcks reads it, in JSON: a text between quotes, a number or a boolean without.</summary>
    private static string Json(YamlNode node) => node switch
    {
        YamlMappingNode members => "{" + string.Join(',', members.Children.Select(member => $"\"{Text(member.Key)}\":{Json(member.Value)}")) + "}",
        YamlSequenceNode elements => "[" + string.Join(',', elements.Children.Select(Json)) + "]",
        YamlScalarNode { Style: YamlDotNet.Core.ScalarStyle.Plain, Value: { } plain } when Unquoted().IsMatch(plain) => plain,
        _ => "\"" + Text(node) + "\"",
    };

    [GeneratedRegex(@"^(true|false|-?[0-9.]+)$")]
    private static partial Regex Unquoted();

    /// <summary>The spaces JSON writes beside a sign.</summary>
    [GeneratedRegex(@"(?<=[,:{}])\s+()|\s+(?=[}])()")]
    private static partial Regex Spaces();

    private sealed class HeldMetadataFolder(ApiMetadataFolder held) : IApiMetadataFolderGateway
    {
        public ValueTask<ApiMetadataFolder> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult(held);
    }

    private sealed class NoBindings : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => ValueTask.FromResult(RepositoryOwners.None());
    }
}
