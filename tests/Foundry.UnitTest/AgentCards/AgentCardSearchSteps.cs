// Bindings of agent-card-search.feature, at the use-case level: the catalogue and the cards as a pass kept them (the cards in the real store
// of files, read by the real reader), then the one search of the portal and of search_apis (SearchCatalogueUseCase, one instance for
// everyone as the host keeps it) and the reading of get_agent_card (ReadRawAgentCardUseCase). The tools have their own integration test.
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.Toolkit.Messages;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.Guides;
using Microsoft.Extensions.Time.Testing;
using Reqnroll;

namespace Foundry.UnitTest.AgentCards;

[Binding]
[Scope(Tag = "agent-card-search")]
public sealed class AgentCardSearchSteps : IDisposable
{
    private static readonly DateTimeOffset Pass = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-agent-card-search-");
    private readonly KeptCatalogue catalogue = new();
    private readonly CountedOperations operations = new();
    private readonly AgentCardReader reader = new();
    private readonly AgentCardsStore store;
    private readonly List<CatalogueEntry> served = [];
    private readonly List<string> skills = [];
    private readonly FakeTimeProvider clock = new(Pass);
    private readonly List<TeamSpaceId> person = [];
    private SearchCatalogueUseCase? search;
    private IKeptCatalogueGateway seen;
    private string written = string.Empty;
    private CatalogueSearchViewModel? found;
    private string? received;
    private Exception? refusal;

    public AgentCardSearchSteps()
    {
        store = new AgentCardsStore(new ApiDocumentFiles(shared.FullName, AgentCardsStore.Folder), clock: clock);
        seen = catalogue;
    }

    public void Dispose() => shared.Delete(recursive: true);

    [Given(@"^l'API (\S+), de (\S+), dont l'agent sait « (.+) », « (.+) », mots-clés « (.+) »$")]
    public async Task AnApiWithAnAgent(string api, string team, string skill, string description, string tags)
    {
        await AnApi(api, team);
        await AlsoCan(api, skill, description, tags);
    }

    [Given(@"^l'API (\S+), de (\S+), sans carte$")]
    public Task AnApi(string api, string team)
    {
        served.Add(Entry(api, ApiOwner.Of([new TeamSpaceId(team)])));
        return ProjectAsync();
    }

    [Given(@"^l'agent de (\S+) sait aussi « (.+) », « (.+) », mots-clés « (.+) »$")]
    public Task AlsoCan(string api, string skill, string description, string tags)
    {
        skills.Add(JsonSerializer.Serialize(new { id = "s" + skills.Count, name = skill, description, tags = tags.Split(", ") }));
        written = WrittenCard.With("skills", "[" + string.Join(',', skills) + "]") + " \r\n";
        return PublishAsync(api, written);
    }

    [Given(@"^l'agent de (\S+) sait aussi traiter (\d+) dossiers, un par compétence$")]
    public async Task ManySkills(string api, int count)
    {
        foreach (var number in Enumerable.Range(1, count))
        {
            await AlsoCan(api, $"Dossier {number:00}", "Traite un dossier.", "dossier");
        }
    }

    [Given(@"^l'agent de (\S+) sait aussi une compétence dont le nom a (\d+) lettres$")]
    public Task AnEndlessName(string api, int letters) => AlsoCan(api, "Interminable " + new string('x', letters), "Un nom.", "nom");

    [When("^cinq secondes passent$")]
    public void SecondsLater() => clock.Advance(AgentCardsStore.KeptAtMost);

    [Given(@"^(\S+) a l'opération « (\S+) »$")]
    public Task WithOperation(string api, string operation) =>
        operations.WriteAsync(ApiIdentity.Of(api, "1.0.0"), new CatalogueOperationDescription([new CatalogueOperation("POST /claims", operation, null, [])]), new OperationsTraffic(Pass, []), [], Stop);

    [Given(@"^le fichier de (\S+) n'est plus une carte valide$")]
    public async Task Breaks(string api) => await store.WriteAsync(new ApiName(api),
        new FolderAgentCard((await store.OfAsync(new ApiName(api), Stop)).Following(FileOf("bb22"), new RepositoryText("{}", Pass), reader.Read("{}")), []), Stop);

    [Given(@"^dommages-team a rendu (\S+) privée$")]
    public void MadePrivate(string api) => seen = new HidingCatalogue(catalogue, PrivateApis.Of([KeyValuePair.Create(new ApiName(api), VisibilityDecisions.Of([new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Lina", new TeamSpaceId("dommages-team")), Pass))]))]));

    [Given(@"^plus aucune équipe ne possède (\S+)$")]
    public Task NoOwner(string api)
    {
        served[served.FindIndex(entry => entry.Api.Identity.Name.Value == api)] = Entry(api, ApiOwner.Common());
        return ProjectAsync();
    }

    [Given(@"^\S+, de (\S+), a cherché « (.+) »$")]
    [When(@"^\S+, de (\S+), cherche « (.+) »$")]
    public async Task Searches(string team, string text) => found = await FoundAsync(team, text);

    [When(@"^la carte de (\S+) dit maintenant « (.+) », « (.+) », mots-clés « (.+) »$")]
    public Task NowSays(string api, string skill, string description, string tags)
    {
        skills.Clear();
        return AlsoCan(api, skill, description, tags);
    }

    [When(@"^la carte de (\S+) est retirée$")]
    public Task Withdrawn(string api) => store.WriteAsync(new ApiName(api), FolderAgentCard.None, Stop);

    [When(@"^\S+, de (\S+), demande la carte de (\S+)$")]
    public async Task Asks(string team, string api)
    {
        refusal = await Record.ExceptionAsync(async () => received = await CardAsync(team, api));
    }

    [When(@"^\S+, de l'entreprise partenaire (\S+), demande la carte de (\S+)$")]
    public async Task APartnerAsks(string company, string api) => refusal = await Record.ExceptionAsync(() =>
        new ReadRawAgentCardUseCase(seen, store, PartnerUser.Of(company)).HandleAsync(new ReadRawAgentCardQuery(new ApiName(api)), Stop));

    [Then("^elle est refusée : le catalogue interne est réservé aux personnes internes$")]
    public void RefusedAsAPartner() => Assert.IsType<NotAnInternalUserException>(refusal);

    [Then(@"^il trouve la compétence « (.+) » de (\S+), de (\S+)$")]
    public void TheSkill(string skill, string api, string team)
    {
        var result = Assert.Single(found!.Results);
        Assert.Equal((CatalogueSearchResultKind.Skill, skill, api, team), (result.Kind, result.Skill, result.Api.Name.Value, Assert.Single(result.Owner.Teams).Value));
        Assert.Equal((1, null, null), (found.Total, result.Operation, result.Field));
    }

    [Then("^il trouve, dans l'ordre : (.+)$")]
    public void InOrder(string names) => Assert.Equal(names.Split(", "), found!.Results.Select(result => result.Skill ?? result.Operation ?? result.Api.Name.Value));

    [Then(@"^(\d+) résultats sont annoncés$")]
    public void Announced(int total) => Assert.Equal(total, found!.Total);

    [Then(@"^il lit un nom de (\d+) caractères$")]
    public void ANameOf(int length) => Assert.Equal(length, Assert.Single(found!.Results).Skill!.Length);

    [Then("^il ne trouve rien$")]
    public void Nothing() => Assert.Equal((0, 0), (found!.Results.Count, found.Total));

    [Then(@"^\S+, de (\S+), trouve « (.+) » en cherchant « (.+) »$")]
    public async Task Finds(string team, string skill, string text) => Assert.Equal(skill, Assert.Single((await FoundAsync(team, text)).Results).Skill);

    [Then(@"^\S+, de (\S+), ne trouve rien en cherchant « (.+) »$")]
    public async Task FindsNothing(string team, string text) => Assert.Equal(0, (await FoundAsync(team, text)).Total);

    [Then("^il reçoit le fichier de l'équipe, au caractère près$")]
    public void AsWritten() => Assert.Equal((written, null), (received, refusal));

    [Then("^il lit « (.+) »$")]
    public void ReadsThat(string text)
    {
        Assert.Equal("orders", Assert.IsType<AgentCardNotFoundException>(refusal).Api.Value);
        Assert.Equal(text, MessageBundle.For(Language.French).Text(AgentCardNotFoundException.Reason));
    }

    [Then(@"^\S+, de (\S+), reçoit pour la carte de (\S+) la réponse d'une API inconnue$")]
    public Task Unknown(string team, string api) => Assert.ThrowsAsync<ApiNotInCatalogueException>(() => CardAsync(team, api));

    [Then(@"^\S+, de (\S+), est refusé pour la carte de (\S+) : l'API n'a pas de propriétaire$")]
    public Task Unowned(string team, string api) => Assert.ThrowsAsync<ApiWithoutOwnerException>(() => CardAsync(team, api));

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static RepositoryFile FileOf(string blob) => new("agent-card.json", new RepositoryContent(new BlobId(blob), null));

    private static CatalogueEntry Entry(string api, ApiOwner owner) => new(new ServedApi(ApiIdentity.Of(api, "1.0.0"), ApiProtocol.Rest), new ApiImport(owner, new ImportDate(null)));

    private Task ProjectAsync() => catalogue.WriteAsync(InternalCatalogue.Of(served, Pass), Stop);

    private Task PublishAsync(string api, string text) =>
        store.WriteAsync(new ApiName(api), new FolderAgentCard(KeptAgentCard.None.Following(FileOf("aa" + skills.Count), new RepositoryText(text, Pass), reader.Read(text)), []), Stop);

    private Task<CatalogueSearchViewModel> FoundAsync(string team, string text)
    {
        person.Clear();
        person.Add(new TeamSpaceId(team));
        search ??= new SearchCatalogueUseCase(seen, SearchedIn.Of(operations), store, reader, new SignedInUser(person, administrator: false));
        return search.HandleAsync(new SearchCatalogueQuery(text), Stop);
    }

    private Task<string> CardAsync(string team, string api) =>
        new ReadRawAgentCardUseCase(seen, store, SignedInUser.MemberOf(team)).HandleAsync(new ReadRawAgentCardQuery(new ApiName(api)), Stop);
}
