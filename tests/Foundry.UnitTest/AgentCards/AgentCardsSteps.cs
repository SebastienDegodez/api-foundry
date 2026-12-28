// Bindings of agent-cards.feature, at the use-case level: a pass writes the catalogue, then keeps the cards of the agents of its APIs
// (KeepAgentCardsUseCase) in the real store of files, read by the real reader; a person reads them through what the catalogue lets them see.
// The repositories are in memory (AgentCardRepositories): the forges have their own tests.
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.Guides;
using Reqnroll;

namespace Foundry.UnitTest.AgentCards;

[Binding]
[Scope(Tag = "agent-cards")]
public sealed class AgentCardsSteps : IDisposable
{
    private const string Claims = "claims";
    private const string Standard = "agent-card.json";

    private static readonly DateTimeOffset Changed = On("2026-12-20");

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-agent-cards-");
    private readonly KeptCatalogue catalogue = new();
    private readonly AgentCardRepositories repositories = new();
    private readonly AgentCardReader reader = new();
    private readonly AgentCardsStore store;
    private readonly List<CatalogueEntry> served = [];
    private IKeptCatalogueGateway seen;
    private ApiAgentCardViewModel? read;

    public AgentCardsSteps()
    {
        store = new AgentCardsStore(new ApiDocumentFiles(shared.FullName, AgentCardsStore.Folder));
        seen = catalogue;
    }

    public void Dispose() => shared.Delete(recursive: true);

    [Given(@"^l'API (\S+) (\S+), de (\S+), dont le contrat est « apis/claims/openapi\.yaml » sur main$")]
    public void TheApi(string api, string version, string team) => Serve(api, version, team);

    [Given(@"^l'API (\S+) (\S+), de (\S+), avec une carte valide$")]
    public void AnotherApi(string api, string version, string team)
    {
        Serve(api, version, team);
        repositories.Of(api).Write(Standard, WrittenCard.Valid, Changed);
    }

    [Given(@"^la carte « (\S+) », modifiée le (\S+) :$")]
    public void ACard(string file, string changedOn, string text) => Repository.Write(file, text, On(changedOn));

    [Given("^une carte valide$")]
    public void AValidCard() => Repository.Write(Standard, WrittenCard.Valid, Changed);

    [Given(@"^une carte valide modifiée le ([\d-]+)$")]
    public void AValidCardOf(string changedOn) => Repository.Write(Standard, WrittenCard.Valid, On(changedOn));

    [Given("^une carte valide où « (\\S+) » vaut « (.*) »$")]
    public void ACardWith(string field, string value) => Repository.Write(Standard, WrittenCard.With(field, value), Changed);

    [Given("^une carte valide modifiée le (\\S+), où « (\\S+) » vaut « (.*) »$")]
    public void ACardWithOn(string changedOn, string field, string value) => Repository.Write(Standard, WrittenCard.With(field, value), On(changedOn));

    [Given(@"^une carte valide où « skills » a (\d+) compétences sans nom$")]
    public void ManyFaults(int count) => ACardWith("skills", "[" + string.Join(',', Enumerable.Range(1, count).Select(number => $$"""{"id":"s{{number}}","description":"d","tags":["t"]}""")) + "]");

    [Given(@"^la carte devient invalide le (\S+)$")]
    public void Breaks(string changedOn) => Repository.Write(Standard, WrittenCard.With("skills", "[]"), On(changedOn));

    [Given(@"^une carte valide de (\d+) octets, dont le dépôt (annonce|n'annonce pas) la taille$")]
    public void ACardOfSize(int bytes, string told)
    {
        Repository.TellsSizes = told == "annonce";
        Repository.Write(Standard, WrittenCard.Of(bytes), Changed);
    }

    [Given("^le dossier du contrat (ne sert que claims|sert aussi une autre API)$")]
    public void TheFolder(string sharing) => repositories.Shared = sharing == "sert aussi une autre API";

    [Given("^les cartes « (.+) » dans ce dossier$")]
    public void TheCards(string files)
    {
        foreach (var file in files.Split(','))
        {
            Repository.Write(file, WrittenCard.With("name", $"\"{file}\""), Changed);
        }
    }

    [Given("^la carte est retirée du dépôt$")]
    public void Withdrawn() => Repository.Withdraw(Standard);

    [Given("^le dépôt de claims n'est plus lu par aucun importer$")]
    public void NoImporter() => repositories.Unbind(Claims);

    [Given("^claims n'est plus que proposée$")]
    public void OnlyProposed() => served[0] = CatalogueEntry.WithoutContract(served[0].Api, served[0].Import.Owner,
        new ContractProposal(new Foundry.Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(Changed, null)), new ProposedShape([])));

    [Given("^le dépôt de claims ne répond plus$")]
    public void NoAnswer() => Repository.Stopped = true;

    [Given("^sinistres-team a rendu claims privée$")]
    public void MadePrivate() => seen = new HidingCatalogue(catalogue, PrivateApis.Of([KeyValuePair.Create(new ApiName(Claims), VisibilityDecisions.Of([new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Lina", new TeamSpaceId("sinistres-team")), Changed))]))]));

    [Given("^plus aucune équipe ne possède claims$")]
    public Task NoOwner()
    {
        served[0] = Entry(Claims, "1.0.0", ApiOwner.Common());
        return catalogue.WriteAsync(InternalCatalogue.Of(served, Changed), Stop);
    }

    [Given("^une passe du catalogue$")]
    public async Task APass()
    {
        await catalogue.WriteAsync(InternalCatalogue.Of(served, Changed), Stop);
        await new KeepAgentCardsUseCase(catalogue, repositories, reader, store).HandleAsync(new KeepAgentCardsCommand(PassId.New()), Stop);
    }

    [When("^une passe du catalogue dit que le dépôt de claims n'a pas répondu$")]
    public async Task APassThatTells()
    {
        var told = await Assert.ThrowsAsync<AggregateException>(APass);
        Assert.Equal("The agent card of claims was not read: CatalogueRepositoryUnavailable", Assert.IsType<AgentCardNotReadException>(Assert.Single(told.InnerExceptions)).Message);
    }

    [When(@"^\S+, de (\S+), ouvre la page de claims$")]
    public async Task Opens(string team) => read = await AgentAsync(Claims, team);

    [Then(@"^il lit l'agent « (.+) », version « (.+) », « (.+) », modifié le (\S+), de (\S+)$")]
    public void TheAgent(string name, string version, string description, string changedOn, string team)
    {
        Assert.Equal((name, version, description, On(changedOn)), (Card.Name, Card.Version, Card.Description, Card.ChangedAt));
        Assert.Equal(ApiOwner.Of([new TeamSpaceId(team)]), Read.Owner);
    }

    [Then("^(?:il|elle) lit l'agent « ([^»]+) »$")]
    public void TheAgentNamed(string name) => Assert.Equal(name, Card.Name);

    [Then(@"^elle lit l'agent « ([^»]+) », modifié le (\S+)$")]
    public void TheAgentOf(string name, string changedOn) => Assert.Equal((name, On(changedOn)), (Card.Name, Card.ChangedAt));

    [Then("^il lit les compétences :$")]
    public void TheSkills(Table expected) => Assert.Equal(
        expected.Rows.Select(row => (row["identifiant"], row["nom"], row["description"], row["mots-clés"])),
        Card.Skills.Select(skill => (skill.Id, skill.Name, skill.Description, string.Join(", ", skill.Tags))));

    [Then("^il lit les adresses :$")]
    public void TheAddresses(Table expected) => Assert.Equal(
        expected.Rows.Select(row => (row["adresse"], row["protocole"], row["version"])),
        Card.Addresses.Select(address => (address.Url, address.Protocol, address.ProtocolVersion)));

    [Then(@"^il lit l'authentification « (\S+) », (\w+), « (.*) »$")]
    public void TheScheme(string name, AgentSchemeKind kind, string detail)
    {
        var scheme = Assert.Single(Card.Schemes);
        Assert.Equal((name, kind, detail), (scheme.Name, scheme.Kind, scheme.Detail));
    }

    [Then("^il ne lit aucune authentification$")]
    public void NoScheme() => Assert.Empty(Card.Schemes);

    [Then("^(?:il|elle) ne lit aucun agent$")]
    public void NoAgent() => Assert.Null(Read.Card);

    [Then("^(?:il|elle) ne lit rien à corriger$")]
    public void NothingToCorrect() => Assert.Null(Read.Refused);

    [Then(@"^elle lit que « (\S+) » est à corriger :$")]
    public void ToCorrect(string file, Table expected)
    {
        Assert.Equal(file, Read.Refused?.File.Name);
        Assert.Equal(expected.Rows.Select(row => (row["endroit"], row["attendu"])), Read.Refused!.Faults.Select(fault => (fault.Place, fault.Expected.ToString())));
    }

    [Then("^elle lit que le fichier est trop long$")]
    public void TooLong()
    {
        NoAgent();
        Assert.Equal([new CardFault(string.Empty, CardExpectation.ShorterFile)], Read.Refused!.Faults);
    }

    [Then(@"^elle lit (\d+) places à corriger$")]
    public void ManyToCorrect(int count) => Assert.Equal(count, Read.Refused?.Faults.Count);

    [Then(@"^la carte a été lue (\d+) fois$")]
    public void Readings(int count) => Assert.Equal(count, Repository.Readings.Count);

    [Then("^Karim lit un agent pour claims et pour rates$")]
    public async Task BothAgents()
    {
        Assert.NotNull((await AgentAsync(Claims, "checkout-team")).Card);
        Assert.NotNull((await AgentAsync("rates", "checkout-team")).Card);
    }

    [Then("^il lit l'agent de « (.+) »$")]
    public void TheCardRead(string file) => Assert.Equal(file, Read.Card?.Name ?? "aucun fichier");

    [Then(@"^\S+, de (\S+), reçoit pour l'agent de claims la réponse d'une API inconnue$")]
    public Task UnknownApi(string team) => Assert.ThrowsAsync<ApiNotInCatalogueException>(() => AgentAsync(Claims, team));

    [Then(@"^\S+, de (\S+), est refusé pour l'agent de claims : l'API n'a pas de propriétaire$")]
    public Task Unowned(string team) => Assert.ThrowsAsync<ApiWithoutOwnerException>(() => AgentAsync(Claims, team));

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private GuideRepository Repository => repositories.Of(Claims);

    private ApiAgentCardViewModel Read => read ?? throw new InvalidOperationException("No page was opened.");

    private AgentCardViewModel Card => Read.Card ?? throw new InvalidOperationException("No agent is shown.");

    private static DateTimeOffset On(string day) => DateTimeOffset.Parse(day, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private Task<ApiAgentCardViewModel> AgentAsync(string api, string team) =>
        new ReadAgentCardUseCase(seen, store, reader, SignedInUser.MemberOf(team)).HandleAsync(new ReadAgentCardQuery(new ApiName(api)), Stop);

    private void Serve(string api, string version, string team)
    {
        served.Add(Entry(api, version, ApiOwner.Of([new TeamSpaceId(team)])));
        repositories.Bind(ApiIdentity.Of(api, version));
    }

    private static CatalogueEntry Entry(string api, string version, ApiOwner owner) =>
        new(new ServedApi(ApiIdentity.Of(api, version), ApiProtocol.Rest), new ApiImport(owner, new ImportDate(null)));
}
