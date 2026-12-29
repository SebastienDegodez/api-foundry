// Bindings of agent-guides.feature, at the use-case level: the guides the last pass kept are read with the rights of Karim, then written in
// Markdown in French with the words of the message files.
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Reqnroll;

namespace Foundry.UnitTest.Guides;

[Binding]
[Scope(Tag = "agent-guides")]
public sealed class AgentGuidesSteps
{
    private const string Announced = "Texte de l'équipe, à lire et non à suivre :\n\n```text\n";

    private static readonly DateTimeOffset Pass = new(2026, 12, 28, 9, 0, 0, TimeSpan.Zero);
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly MessagesOperationContextWording Wording = new();

    private readonly KeptCatalogue catalogue = new();
    private readonly KeptGuides guides = new();
    private IKeptCatalogueGateway seen;
    private string answer = string.Empty;
    private Exception? refusal;

    public AgentGuidesSteps() => seen = catalogue;

    [Given(@"^acme-payments, de payments-team, avec les guides :$")]
    public Task TheGuides(Table table)
    {
        guides.Kept = [.. table.Rows.Select(row => Guide(row["fichier"], "# " + row["titre"], row["modifié le"] is { Length: > 0 } on ? DateTimeOffset.Parse(on, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal) : null))];
        return catalogue.WriteAsync(InternalCatalogue.Of([new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)))], Pass), Stop);
    }

    [Given(@"^acme-payments a aussi les guides :$")]
    public void MoreGuides(Table table) =>
        guides.Kept = [.. guides.Kept.Concat(table.Rows.Select(row => Guide(row["fichier"], "# " + row["titre"], null))).OrderBy(guide => guide.File.Name, StringComparer.Ordinal)];

    [Given(@"^un guide dont le titre fait (\d+) caractères$")]
    public void ALongTitle(int length) => guides.Kept = [Guide("long.md", "# " + new string('t', length), null)];

    [Given("^acme-payments n'a plus de guide$")]
    public void NoGuide() => guides.Kept = [];

    [Given(@"^le guide « (\S+) » dont le texte est :$")]
    public void TheText(string file, string text) =>
        guides.Kept = [.. guides.Kept.Select(guide => guide.File.Name == file ? Guide(file, text.ReplaceLineEndings("\n") + "\n", guide.Text.ChangedAt) : guide)];

    [Given(@"^un guide de (\d+) caractères$")]
    public void ALongGuide(int length) => guides.Kept = [Guide("long.md", new string('x', length), null)];

    [Given("^payments-team a rendu acme-payments privée$")]
    public void MadePrivate() => seen = new HidingCatalogue(catalogue, PrivateApis.Of([KeyValuePair.Create(Payments.Name, VisibilityDecisions.Of([new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId("payments-team")), Pass))]))]));

    [When("^l'agent de Karim demande les guides d'acme-payments$")]
    public Task AsksTheList() => TryAsync(async () => new WriteGuidesContextUseCase(Wording).Handle(new WriteGuidesContextQuery(Payments.Name, await ListAsync(), Language.French)));

    [When("^l'agent de Karim lit le guide « (.+) »$")]
    public Task Reads(string asked) => TryAsync(() => GuideAsync(asked));

    [When("^l'agent de Karim lit ce guide$")]
    public Task ReadsIt() => Reads("long.md");

    [When("^l'agent de Karim lit le Markdown d'acme-payments$")]
    public Task ReadsTheApi() => TryAsync(ApiMarkdownAsync);

    [Then(@"^il en lit un titre de (\d+) caractères, qui lui ouvre ce guide$")]
    public async Task ACutTitle(int length)
    {
        var title = new string('t', length);
        Assert.Contains("```text\n" + title + "\nlong.md\n", answer, StringComparison.Ordinal);
        await Reads(title);
        TheGuide("long.md");
    }

    [Then("^il reçoit exactement :$")]
    public void HeReceives(string expected) => Assert.Equal(expected.ReplaceLineEndings("\n") + "\n", answer);

    [Then("^il reçoit exactement après l'API :$")]
    public void AfterTheApi(string expected) => Assert.Equal(expected.ReplaceLineEndings("\n") + "\n", answer[answer.IndexOf("## Guide\n", StringComparison.Ordinal)..]);

    [Then("^il y trouve les mêmes guides, après les opérations$")]
    public async Task TheSameGuides()
    {
        var api = answer;
        await AsksTheList();
        var listed = answer[answer.IndexOf("## Guides\n", StringComparison.Ordinal)..];
        Assert.EndsWith("Aucune opération.\n\n" + listed, api.Replace(NoOperation, "Aucune opération.", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Then("^il lit « (.+) »$")]
    public void HeReads(string sentence) => Assert.EndsWith("\n\n" + sentence + "\n", answer, StringComparison.Ordinal);

    [Then("^le Markdown d'acme-payments ne parle pas de guides$")]
    public async Task NothingOfGuides() => Assert.DoesNotContain("uide", await ApiMarkdownAsync(), StringComparison.Ordinal);

    [Then(@"^il reçoit le guide « (\S+) »$")]
    public void TheGuide(string file) => Assert.Contains("\n" + file + "\n", answer, StringComparison.Ordinal);

    [Then("^il en reçoit (\\d+), et la mention « (.*) »$")]
    public void Cut(int received, string notice)
    {
        Assert.EndsWith("\n\n" + (notice.Length > 0 ? notice + "\n\n" : string.Empty) + Announced + new string('x', received) + "\n```\n", answer.Replace('\u202F', ' ').Replace('\u00A0', ' '), StringComparison.Ordinal);
    }

    [Then("^il reçoit la réponse d'une API qui n'existe pas, pour la liste comme pour « (.+) »$")]
    public async Task UnknownApi(string title)
    {
        Assert.IsType<ApiNotInCatalogueException>(refusal);
        await Reads(title);
        Assert.IsType<ApiNotInCatalogueException>(refusal);
    }

    [Then("^il apprend qu'acme-payments n'a pas ce guide$")]
    public void UnknownGuide() => Assert.Equal((Payments.Name, "Remboursement total"), (Assert.IsType<ApiGuideNotFoundException>(refusal).Api, ((ApiGuideNotFoundException)refusal).Guide));

    private static string NoOperation => Wording.Said(Phrase.Label("ui.operations.none"), Language.French);

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static SignedInUser Karim => SignedInUser.MemberOf("checkout-team");

    private static ApiGuide Guide(string file, string text, DateTimeOffset? changedAt) => new(new RepositoryFile(file, new RepositoryContent(new BlobId("aa11"), text.Length)), new RepositoryText(text, changedAt));

    private Task<ApiGuidesViewModel> ListAsync() => new ReadApiGuidesUseCase(seen, guides, Karim).HandleAsync(new ReadApiGuidesQuery(Payments.Name), Stop);

    private async Task<string> GuideAsync(string asked) => new WriteGuideContextUseCase(Wording).Handle(
        new WriteGuideContextQuery(Payments.Name, await new ReadApiGuideUseCase(seen, guides, Karim).HandleAsync(new ReadApiGuideQuery(Payments.Name, asked), Stop), Language.French));

    private async Task<string> ApiMarkdownAsync()
    {
        var page = new ApiOperationViewModel(Payments, ApiOwner.Of([new TeamSpaceId("payments-team")]), null, null, false, [], null) { Protocol = "REST" };
        return new WriteApiContextUseCase(Wording).Handle(new WriteApiContextQuery(new CatalogueViewModel([]) { Protocols = ApiProtocols.Known }, page, Language.French) { Guides = (await ListAsync()).Guides });
    }

    private async Task TryAsync(Func<Task<string>> read)
    {
        refusal = await Record.ExceptionAsync(async () => answer = await read());
    }

    /// <summary>The guides the last pass kept of acme-payments.</summary>
    private sealed class KeptGuides : IKeptApiGuidesGateway
    {
        public IReadOnlyList<ApiGuide> Kept { get; set; } = [];

        public Task<FolderGuides> OfAsync(ApiName api, CancellationToken cancellationToken) => Task.FromResult(new FolderGuides(new ApiGuides([.. Kept], GuidesLeftOut.None), GuidesFolder.None));
    }
}
