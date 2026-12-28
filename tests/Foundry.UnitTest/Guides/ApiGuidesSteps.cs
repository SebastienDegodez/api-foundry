// Bindings of api-guides.feature, at the use-case level: a pass writes the catalogue, then keeps the guides of its APIs (KeepApiGuidesUseCase)
// in the real store of files; a person reads them through what the catalogue lets them see. The repositories are in memory
// (GuideRepositories): the forges have their own tests.
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Reqnroll;

namespace Foundry.UnitTest.Guides;

[Binding]
[Scope(Tag = "api-guides")]
public sealed class ApiGuidesSteps : IDisposable
{
    private const string Payments = "acme-payments";

    private static readonly DateTimeOffset Changed = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-guides-");
    private readonly KeptCatalogue catalogue = new();
    private readonly GuideRepositories repositories = new();
    private readonly ApiGuidesStore store;
    private readonly List<CatalogueEntry> served = [];
    private IKeptCatalogueGateway seen;
    private ApiGuidesViewModel? read;

    public ApiGuidesSteps()
    {
        store = new ApiGuidesStore(new ApiDocumentFiles(shared.FullName, ApiGuidesStore.Folder));
        seen = catalogue;
    }

    public void Dispose() => shared.Delete(recursive: true);

    [Given(@"^l'API (\S+) (\S+), de (\S+), dont le contrat est « apis/payments/openapi\.yaml » sur main$")]
    public void TheApi(string api, string version, string team) => Serve(api, version, team);

    [Given(@"^l'API (\S+) (\S+), de (\S+), avec le guide « (.+) » intitulé « (.+) »$")]
    public void AnotherApi(string api, string version, string team, string file, string title)
    {
        Serve(api, version, team);
        repositories.Of(api).Write(file, "# " + title, Changed);
    }

    [Given(@"^le guide « (\S+) », modifié le (\S+) :$")]
    public void AGuide(string file, string changedOn, string text) =>
        repositories.Of(Payments).Write(file, text, DateTimeOffset.Parse(changedOn, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal));

    [Given(@"^le guide « (\S+) » intitulé « (.+) »$")]
    public void ATitledGuide(string file, string title) => repositories.Of(Payments).Write(file, "# " + title, Changed);

    [Given(@"^le guide « (\S+) » dont le texte est « ((?s:.*)) »$")]
    public void AGuideOfText(string file, string text) => repositories.Of(Payments).Write(file, text, Changed);

    [Given(@"^le guide « (\S+) » de (\d+) octets, dont le dépôt (annonce|n'annonce pas) la taille$")]
    public void AGuideOfSize(string file, int bytes, string told)
    {
        var repository = repositories.Of(Payments);
        repository.TellsSizes = told == "annonce";
        // The last letter weighs two bytes: the limit counts bytes, not letters.
        repository.Write(file, new string('a', bytes - 2) + "é", Changed);
    }

    [Given(@"^(\d+) guides$")]
    public void ManyGuides(int count)
    {
        foreach (var number in Enumerable.Range(1, count).Reverse())
        {
            repositories.Of(Payments).Write($"{number:00}.md", $"# Guide {number}", Changed);
        }
    }

    [Given(@"^le guide « (\S+) » est retiré du dépôt$")]
    public void Withdrawn(string file) => repositories.Of(Payments).Withdraw(file);

    [Given("^le dépôt d'acme-payments n'est plus lu par aucun importer$")]
    public void NoImporter() => repositories.Unbind(Payments);

    [Given("^le dépôt d'acme-payments ne répond plus$")]
    public void NoAnswer() => repositories.Of(Payments).Stopped = true;

    [Given(@"^le dépôt d'acme-payments cesse de répondre après (\d+) guide$")]
    public void StopsAfter(int readings) => repositories.Of(Payments).AnswersLeft = readings;

    [Given("^payments-team a rendu acme-payments privée$")]
    public void MadePrivate() => seen = new HidingCatalogue(catalogue, PrivateApis.Of([KeyValuePair.Create(new ApiName(Payments), MadePrivateByPayments())]));

    [Given("^plus aucune équipe ne possède acme-payments$")]
    public Task NoOwner()
    {
        served[0] = Entry(Payments, "2.3.0", ApiOwner.Common());
        return catalogue.WriteAsync(InternalCatalogue.Of(served, Changed), Stop);
    }

    [Given("^une passe du catalogue$")]
    public async Task APass()
    {
        await catalogue.WriteAsync(InternalCatalogue.Of(served, Changed), Stop);
        await new KeepApiGuidesUseCase(catalogue, repositories, store).HandleAsync(new KeepApiGuidesCommand(PassId.New()), Stop);
    }

    [When("^une passe du catalogue dit que le dépôt d'acme-payments n'a pas répondu$")]
    public async Task APassThatTells()
    {
        var told = await Assert.ThrowsAsync<AggregateException>(APass);
        Assert.Equal("The guides of acme-payments were not read: CatalogueRepositoryUnavailable", Assert.IsType<ApiGuidesNotReadException>(Assert.Single(told.InnerExceptions)).Message);
    }

    [When(@"^une passe du catalogue ne lit que « (\S+) »$")]
    public async Task APassThatReadsOnly(string file)
    {
        repositories.Of(Payments).Readings.Clear();
        await APass();
        Assert.Equal([file], repositories.Of(Payments).Readings);
    }

    [When(@"^\S+, de (\S+), ouvre les guides d'acme-payments$")]
    public async Task Opens(string team) => read = await GuidesAsync(Payments, team);

    [Then("^(?:il|elle) lit la liste :$")]
    public void TheList(Table expected) => Assert.Equal(
        expected.Rows.Select(row => (row["fichier"], row["titre"], row["modifié le"])),
        Read.Guides.Select(guide => (guide.Name, guide.Title, guide.ChangedAt?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty)));

    [Then(@"^les guides sont ceux de (\S+)$")]
    public void TheTeam(string team) => Assert.Equal(ApiOwner.Of([new TeamSpaceId(team)]), Read.Owner);

    [Then(@"^le guide « (\S+) » donne à Karim le texte de l'équipe, sans changement$")]
    public async Task TheText(string file)
    {
        var guide = await GuideAsync(file, "checkout-team");
        Assert.Equal((repositories.Of(Payments).TextOf(file), Read.Owner, Read.Guides[0]), (guide.Text, guide.Owner, guide.Guide));
    }

    [Then("^il lit les titres « (.+) »$")]
    public void TheTitles(string titles) => Assert.Equal(titles, Titles(Read));

    [Then(@"^Karim lit pour (\S+) les titres « (.+) »$")]
    public async Task TheTitlesOf(string api, string titles) => Assert.Equal(titles, Titles(await GuidesAsync(api, "checkout-team")));

    [Then("^il ne lit aucun guide$")]
    public void NoGuide() => Assert.Equal((0, null), (Read.Guides.Count, Read.LeftOut));

    [Then("^elle lit 50 guides, du premier au cinquantième$")]
    public void TheFirstFifty() => Assert.Equal(Enumerable.Range(1, 50).Select(number => $"Guide {number}"), Read.Guides.Select(guide => guide.Title));

    [Then(@"^elle est prévenue que (\d+) guides dépassent la limite de (\d+)$")]
    public void TooMany(int count, int most) => Assert.Equal((count, most, 0), (Read.LeftOut?.TooMany, Read.LeftOut?.Most, Read.LeftOut?.TooLong.Count));

    [Then(@"^elle est prévenue que « (.*) » dépasse la limite de (\d+) Ko$")]
    public void TooLong(string files, int kilobytes)
    {
        Assert.Equal(files, string.Join(", ", Read.LeftOut?.TooLong ?? []));
        Assert.Equal(files.Length == 0 ? null : kilobytes, Read.LeftOut?.LongestKilobytes);
        Assert.Equal(files.Length == 0 ? "A, 02-long" : "A", Titles(Read));
    }

    [Then(@"^« (\S+) » a été lu (\d+) fois$")]
    public void Readings(string file, int count) => Assert.Equal(count, repositories.Of(Payments).Readings.Count(name => name == file));

    [Then("^il n'est prévenu de rien$")]
    public void ToldNothing() => Assert.Null(Read.LeftOut);

    [Then(@"^\S+, de (\S+), reçoit pour les guides d'acme-payments la réponse d'une API inconnue$")]
    public Task UnknownApi(string team) => Assert.ThrowsAsync<ApiNotInCatalogueException>(() => GuidesAsync(Payments, team));

    [Then(@"^\S+, de (\S+), reçoit pour le guide « (\S+) » la réponse d'une API inconnue$")]
    public Task UnknownApiOfAGuide(string team, string file) => Assert.ThrowsAsync<ApiNotInCatalogueException>(() => GuideAsync(file, team));

    [Then(@"^\S+, de (\S+), est refusé pour les guides d'acme-payments : l'API n'a pas de propriétaire$")]
    public Task Unowned(string team) => Assert.ThrowsAsync<ApiWithoutOwnerException>(() => GuidesAsync(Payments, team));

    [Then(@"^\S+, de (\S+), reçoit pour le guide « (\S+) » la réponse d'un guide inconnu$")]
    public async Task UnknownGuide(string team, string file)
    {
        var refusal = await Assert.ThrowsAsync<ApiGuideNotFoundException>(() => GuideAsync(file, team));
        Assert.Equal((Payments, file), (refusal.Api.Value, refusal.Guide));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private ApiGuidesViewModel Read => read ?? throw new InvalidOperationException("No guides were opened.");

    private static string Titles(ApiGuidesViewModel guides) => string.Join(", ", guides.Guides.Select(guide => guide.Title));

    private Task<ApiGuidesViewModel> GuidesAsync(string api, string team) =>
        new ReadApiGuidesUseCase(seen, store, SignedInUser.MemberOf(team)).HandleAsync(new ReadApiGuidesQuery(new ApiName(api)), Stop);

    private Task<ApiGuideViewModel> GuideAsync(string file, string team) =>
        new ReadApiGuideUseCase(seen, store, SignedInUser.MemberOf(team)).HandleAsync(new ReadApiGuideQuery(new ApiName(Payments), file), Stop);

    private void Serve(string api, string version, string team)
    {
        served.Add(Entry(api, version, ApiOwner.Of([new TeamSpaceId(team)])));
        repositories.Bind(ApiIdentity.Of(api, version));
    }

    private static VisibilityDecisions MadePrivateByPayments() => VisibilityDecisions.Of([new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private),
        new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId("payments-team")), Changed))]);

    private static CatalogueEntry Entry(string api, string version, ApiOwner owner) =>
        new(new ServedApi(ApiIdentity.Of(api, version), ApiProtocol.Rest), new ApiImport(owner, new ImportDate(null)));

    /// <summary>The catalogue of the last pass, with the APIs their team made private.</summary>
    private sealed class HidingCatalogue(IKeptCatalogueGateway kept, PrivateApis hidden) : IKeptCatalogueGateway
    {
        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => kept.ReadAsync(cancellationToken);

        public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(hidden);
    }
}
