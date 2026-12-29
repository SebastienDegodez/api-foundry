// Bindings of contract-score.feature, at the use-case level: a pass keeps the catalogue and the text of each contract (the
// in-memory catalogue of CatalogueSources, the texts in the files the replicas share), then scores them
// (PlanScoringsUseCase then RunScoringsUseCase, the real parser and the real stores); a person reads the score (ReadContractScoreUseCase) through
// what the catalogue publishes. The clock is the date of the pass, in UTC.
using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractScores;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.ContractScores;
using Foundry.Infrastructure.ContractScores.Contract;
using Foundry.Infrastructure.ContractScores.Contributions;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Reqnroll;

namespace Foundry.UnitTest.ContractScores;

[Binding]
[Scope(Tag = "contract-score")]
public sealed partial class ContractScoreSteps : IDisposable
{
    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "ContractScores", "reference");

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-contract-score-");
    private readonly CatalogueSources sources = new();
    private readonly Dictionary<ApiIdentity, string> held = [];
    private readonly List<CatalogueEntry> entries = [];
    private readonly FileApiOperationsStore texts;
    private readonly ScoreStore scores;
    private readonly ScoringTaskStore tasks;
    private readonly FailingReadings readings = new();
    private ContractScoreViewModel? read;
    private ContractScoresViewModel? list;
    private ContractAppraisalViewModel? appraised;
    private Exception? refusal;

    public ContractScoreSteps()
    {
        texts = new FileApiOperationsStore(shared.FullName);
        scores = new ScoreStore(new ApiDocumentFiles(shared.FullName, ScoreStore.Folder));
        tasks = new ScoringTaskStore(new ApiDocumentFiles(shared.FullName, ScoringTaskStore.Folder));
    }

    public void Dispose() => shared.Delete(recursive: true);

    [Given(@"^(.+ API) (\S+), de (\S+), importée dans Microcks avec le contrat « (\S+) »$")]
    public void AnApiOfATeam(string name, string version, string team, string contract) =>
        Import(ApiIdentity.Of(name, version), ApiOwner.Of([new TeamSpaceId(team)]), contract);

    [Given("^(.+ API) (\\S+), de (\\S+), importée dans Microcks avec le contrat « (\\S+) », (sans clé d'idempotence|avec une référence cassée|avec un serveur en http|avec un contact)$")]
    public void AnApiWithAChange(string name, string version, string team, string contract, string change)
    {
        AnApiOfATeam(name, version, team, contract);
        Change(ApiIdentity.Of(name, version), change);
    }

    [Given(@"^(.+ API) (\S+), sans équipe, importée dans Microcks avec le contrat « (\S+) »$")]
    public void AnApiOfNoTeam(string name, string version, string contract) => Import(ApiIdentity.Of(name, version), ApiOwner.Of([]), contract);

    [Given(@"^l'API GraphQL (.+) (\S+), de (\S+), importée dans Microcks$")]
    public void AGraphQlApi(string name, string version, string team)
    {
        List(ApiIdentity.Of(name, version), ApiProtocol.GraphQl, ApiOwner.Of([new TeamSpaceId(team)]));
        held[ApiIdentity.Of(name, version)] = TextOf("claims-api-1.0.yaml");
    }

    [Given(@"^(.+ API) (\S+) réimportée comme API GraphQL$")]
    public void ImportedAsGraphQl(string name, string version) => ImportAs(ApiProtocol.GraphQl, ApiIdentity.Of(name, version));

    [Given(@"^l'API d'événements (.+) (\S+), de (\S+), importée dans Microcks avec le contrat « (\S+) »$")]
    public void AnEventsApi(string name, string version, string team, string contract)
    {
        List(ApiIdentity.Of(name, version), ApiProtocol.Events, ApiOwner.Of([new TeamSpaceId(team)]));
        held[ApiIdentity.Of(name, version)] = TextOf(contract);
    }

    [Given(@"^(.+ API) (\S+) réimportée comme API d'événements avec le contrat « (\S+) »$")]
    public void ImportedAsEvents(string name, string version, string contract)
    {
        ImportAs(ApiProtocol.Events, ApiIdentity.Of(name, version));
        held[ApiIdentity.Of(name, version)] = TextOf(contract);
    }

    private void ImportAs(ApiProtocol protocol, ApiIdentity api)
    {
        entries.RemoveAll(entry => entry.Api.Identity == api);
        List(api, protocol, ApiOwner.Of([new TeamSpaceId("claims-team")]));
    }

    [Given(@"^(.+ API) (\S+), de (\S+) et de (\S+), importée dans Microcks avec le contrat « (\S+) »$")]
    public void AnApiOfTwoTeams(string name, string version, string team, string other, string contract) =>
        Import(ApiIdentity.Of(name, version), ApiOwner.Of([new TeamSpaceId(team), new TeamSpaceId(other)]), contract);

    [Given(@"^(.+ API) (\S+), de (\S+), importée dans Microcks avec un contrat qui fait échouer la lecture$")]
    public void AnApiThatFails(string name, string version, string team)
    {
        List(ApiIdentity.Of(name, version), ApiProtocol.Rest, ApiOwner.Of([new TeamSpaceId(team)]));
        held[ApiIdentity.Of(name, version)] = FailingReadings.Text;
    }

    [When(@"^une passe du catalogue le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) signale que (.+) n'a pas pu être notée$")]
    public async Task AFailedPass(string day, string time, string api)
    {
        var failed = await Assert.ThrowsAsync<AggregateException>(() => APass(day, time));
        Assert.Contains(api, Assert.IsType<ContractNotScoredException>(Assert.Single(failed.InnerExceptions)).Message, StringComparison.Ordinal);
    }

    [Given(@"^(.+ API) (\S+), de (\S+), sans contrat dans Microcks, dont le contrat « (\S+) » est proposé$")]
    public void AProposedContract(string name, string version, string team, string contract)
    {
        var api = ApiIdentity.Of(name, version);
        entries.Add(CatalogueEntry.WithoutContract(new ServedApi(api, ApiProtocol.Rest), ApiOwner.Of([new TeamSpaceId(team)]),
            new ContractProposal(new Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(DateTimeOffset.UnixEpoch, null)), new ProposedShape([]))));
        held[api] = TextOf(contract);
    }

    [Given(@"^(\S+) rend (.+) privée$")]
    public Task MadePrivate(string team, string api) =>
        new ChooseApiVisibilityUseCase(sources, new FileVisibilityJournal(shared.FullName), new InstanceClock(), SignedInUser.ManagerOf(team)).HandleAsync(
            new ChooseApiVisibilityCommand(new VisibilityDecisionId(Guid.NewGuid()), new ApiName(api), ApiVisibility.Private, "Lina"), Stop);

    [Given(@"^(.+ API) (\S+) réimportée avec le contrat « (\S+) »$")]
    public void ImportedAgain(string name, string version, string contract) => held[ApiIdentity.Of(name, version)] = TextOf(contract);

    [Given("^(.+ API) (\\S+) réimportée avec le contrat « (\\S+) », (sans clé d'idempotence|avec un commentaire|avec un contact|avec ses champs décrits, un contact et une licence|avec un maximum à chaque liste et un envoi plus léger)$")]
    public void ImportedAgainWithAChange(string name, string version, string contract, string change)
    {
        ImportedAgain(name, version, contract);
        Change(ApiIdentity.Of(name, version), change);
    }

    [Given(@"^(.+ API) passée de (\S+) à (\S+) avec le contrat « (\S+) »$")]
    public void ImportedInAnotherVersion(string name, string former, string version, string contract)
    {
        var index = entries.FindIndex(entry => entry.Api.Identity == ApiIdentity.Of(name, former));
        entries[index] = new CatalogueEntry(new ServedApi(ApiIdentity.Of(name, version), ApiProtocol.Rest), entries[index].Import);
        held.Remove(ApiIdentity.Of(name, former));
        ImportedAgain(name, version, contract);
    }

    [Given(@"^(.+ API) passée de (\S+) à (\S+) avec un contrat illisible$")]
    public void ImportedInAnUnreadableVersion(string name, string former, string version)
    {
        ImportedInAnotherVersion(name, former, version, "claims-api-1.0.yaml");
        ImportedUnreadable(name, version);
    }

    [Given(@"^(.+ API) passée de (\S+) à (\S+), dont Microcks ne donne pas encore le contrat$")]
    public void ImportedInAVersionWithoutText(string name, string former, string version)
    {
        ImportedInAnotherVersion(name, former, version, "claims-api-1.0.yaml");
        held.Remove(ApiIdentity.Of(name, version));
    }

    [Given(@"^(.+ API) (\S+), de (\S+), importée dans Microcks avec un contrat illisible$")]
    public void AnUnreadableApi(string name, string version, string team)
    {
        AnApiThatFails(name, version, team);
        ImportedUnreadable(name, version);
    }

    [Given(@"^(.+ API) (\S+) réimportée avec un contrat qui fait échouer la lecture$")]
    public void ImportedToFail(string name, string version) => held[ApiIdentity.Of(name, version)] = FailingReadings.Text;

    [Given(@"^(.+ API) (\S+) réimportée avec un contrat illisible$")]
    public void ImportedUnreadable(string name, string version) => held[ApiIdentity.Of(name, version)] = "openapi: 3.0.3\npaths: [";

    [Given(@"^une passe du catalogue le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public async Task APass(string day, string time)
    {
        var at = At(day, time);
        await KeepAsync(at);
        await PassOfScoresAsync(at);
    }

    [Given(@"^une passe du catalogue le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}), à laquelle Microcks ne répond pas$")]
    public Task APassWithoutMicrocks(string day, string time) => PassOfScoresAsync(At(day, time));

    [Given(@"^une passe du catalogue lue le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) et notée à (\d{2}:\d{2})$")]
    public async Task ASlowPass(string day, string time, string scored)
    {
        await KeepAsync(At(day, time));
        await PassOfScoresAsync(At(day, scored));
    }

    [Given(@"^(.+ API) (\S+) notée le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) par une grille que cette version de Foundry ne connaît pas$")]
    public async Task ScoredByALaterGrid(string name, string version, string day, string time)
    {
        var kept = await scores.OfAsync(new ApiName(name), Stop);
        Assert.Equal(new ApiVersion(version), kept?.Last.Origin.Text.Api.Version);
        await scores.WriteAsync(kept! with { Last = kept.Last with { Origin = kept.Last.Origin with { Scoring = new Scoring(ScoringGrid.Version + 1, At(day, time)) } } }, Stop);
    }

    [Given(@"^(.+ API) (\S+) retirée de Microcks$")]
    public void Withdrawn(string name, string version) => entries.RemoveAll(entry => entry.Api.Identity == ApiIdentity.Of(name, version));

    private async Task PassOfScoresAsync(DateTimeOffset at)
    {
        await PlanAsync(at);
        await RunAsync(at, scores);
    }

    [Given(@"^(.+ API) (\S+) notée par la première grille le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public async Task ScoredByTheFirstGrid(string name, string version, string day, string time)
    {
        var at = At(day, time);
        await KeepAsync(at);
        var contract = await Published().ContractOfAsync(ApiIdentity.Of(name, version), Stop);
        Assert.NotNull(contract);
        var read = Assert.IsType<ContractToScore>(readings.Read(contract.Content, Stop));
        await scores.WriteAsync(ScoreHistory.StartedBy(KeptScore.Of(contract.Text, read, new Scoring(1, at))), Stop);
    }

    private async Task KeepAsync(DateTimeOffset at)
    {
        await sources.WriteAsync(InternalCatalogue.Of(entries, at), Stop);
        await new ProjectApiOperationsUseCase(
            sources, new TextsWithEventContracts(new PublishedContractTexts(new HeldContracts(held), new ContractOperationsDescriptions(new YamlContractDescriptions()), new HeldContracts(held)), new HeldContracts(held), new ContractChannelsDescriptions(new YamlChannelDescriptions())), texts, sources, NoExampleRequests.Instance)
            .HandleAsync(new ProjectApiOperationsCommand(PassId.New()), Stop);
    }

    [When(@"^\S+, de (\S+), lit la note de (.+)$")]
    public async Task SomeoneReads(string team, string api) => read = await ReadAsync(api, SignedInUser.MemberOf(team));

    [When("^\\S+, de (\\S+), fait noter le contrat « (\\S+) » qu'(?:il|elle) n'a pas importé$")]
    public void SomeoneAppraises(string team, string contract) => appraised = Appraise(TextOf(contract), SignedInUser.MemberOf(team));

    [When("^\\S+, de (\\S+), fait noter un contrat (.+)$")]
    public void SomeoneAppraisesWhatCannotBeRead(string team, string flaw) =>
        refusal = Record.Exception(() => Appraise(Unreadable(flaw), SignedInUser.MemberOf(team)));

    [When("^un partenaire fait noter le contrat « (\\S+) »$")]
    public void APartnerAppraises(string contract) => refusal = Record.Exception(() => Appraise(TextOf(contract), PartnerUser.Of("acme-retail")));

    [Then("^ce contrat vaut (\\d+) / (\\d+) pour les agents et (\\d+) / (\\d+) pour les humains$")]
    public void TheAppraisal(int agents, int agentsPossible, int humans, int humansPossible) =>
        Assert.Equal((agents, agentsPossible, humans, humansPossible), (Appraised.Agents.Earned, Appraised.Agents.Possible, Appraised.Humans.Earned, Appraised.Humans.Possible));

    [Then("^« (\\S+) » y rapporte (\\d+) / (\\d+) aux agents, « (\\S+) » (\\d+) / (\\d+) aux humains$")]
    public void TheCriteria(string forAgents, int agents, int agentsPossible, string forHumans, int humans, int humansPossible)
    {
        Assert.Contains((forAgents, agents, agentsPossible), PointsOf(Appraised.Agents));
        Assert.Contains((forHumans, humans, humansPossible), PointsOf(Appraised.Humans));
    }

    private static IEnumerable<(string, int, int)> PointsOf(AudienceScoreViewModel score) =>
        Assert.IsAssignableFrom<IReadOnlyList<CriterionPointsViewModel>>(score.Criteria).Select(points => (points.Criterion, points.Earned, points.Possible));

    [Then("^il reste à y corriger, d'abord, « (\\S+) » : (\\d+) points? pour les agents, (\\d+) pour les humains$")]
    public void LeftToCorrect(string criterion, int agents, int humans) =>
        Assert.Equal((criterion, agents, humans), (Appraised.Improvements[0].Criterion, Appraised.Improvements[0].Agents, Appraised.Improvements[0].Humans));

    [Then("^la note est refusée : (.+)$")]
    public void NotAppraised(string reason) => Assert.Equal(reason, refusal switch
    {
        ContractNotReadableException unreadable => unreadable.Reason.Code(),
        ContractNotSelfContainedException leaving => ContractNotSelfContainedException.Reason + " " + leaving.Reference,
        ContractNotSupportedException => ContractNotSupportedException.Reason,
        _ => refusal?.ToString(),
    });

    private ContractAppraisalViewModel Appraised => Assert.IsType<ContractAppraisalViewModel>(appraised);

    private ContractAppraisalViewModel Appraise(string content, IUserAuthorization person) =>
        new AppraiseContractUseCase(readings, person).Handle(new AppraiseContractQuery(content), Stop);

    private static string Unreadable(string flaw) => flaw switch
    {
        "qui n'est ni de l'OpenAPI ni de l'AsyncAPI" => "swagger: '2.0'\n",
        "qui écrit deux fois la même clé" => "openapi: 3.0.3\ninfo: { title: a, version: '1' }\ninfo: { title: b, version: '1' }\npaths: {}\n",
        "plus grand que ce que Foundry lit" => "openapi: 3.0.3\ninfo: { title: a, version: '1', description: " + new string('a', 3 * 1024 * 1024) + " }\npaths: {}\n",
        "que le lecteur ne comprend pas" => FailingReadings.Unforeseeable,
        "qui renvoie à un autre document" => "openapi: 3.0.3\ninfo: { title: a, version: '1' }\npaths: { /a: { $ref: 'https://elsewhere.example.test/a.yaml' } }\n",
        _ => throw new ArgumentOutOfRangeException(nameof(flaw), flaw, null),
    };

    [When(@"^un partenaire lit la note de (.+)$")]
    public async Task APartnerReads(string api) => refusal = await Record.ExceptionAsync(() => ReadAsync(api, PartnerUser.Of("acme-retail")));

    [When(@"^\S+, de (\S+), lit les statuts du catalogue$")]
    public async Task SomeoneReadsTheStatuses(string team) => list = await ListAsync(SignedInUser.MemberOf(team));

    [When("^un partenaire lit les statuts du catalogue$")]
    public async Task APartnerReadsTheStatuses() => refusal = await Record.ExceptionAsync(() => ListAsync(PartnerUser.Of("acme-retail")));

    [Then("^il lit les statuts :$")]
    public void TheStatuses(Table expected) =>
        Assert.Equal(expected.Rows.Select(row => (row["API"], row["agents"], row["humains"])),
            Assert.IsType<ContractScoresViewModel>(list).Scores.Select(score => (score.Api, Written(score.Agents), Written(score.Humans))));

    [Then("^il ne lit aucun statut$")]
    public void NoStatus() => Assert.Empty(Assert.IsType<ContractScoresViewModel>(list).Scores);

    [Then(@"^(?:il|elle) lit « Agents : (\d+) / (\d+) » et « Humains : (\d+) / (\d+) »$")]
    public void TheTotals(int agents, int agentsPossible, int humans, int humansPossible) =>
        Assert.Equal((agents, agentsPossible, humans, humansPossible), (Read.Agents.Earned, Read.Agents.Possible, Read.Humans.Earned, Read.Humans.Possible));

    [Then(@"^il lit le statut « (\S+) » à (\d+) % pour les (agents|humains), (sans plafond|plafonné par « \S+ »)$")]
    public void TheStatus(string status, int percent, string audience, string limit)
    {
        var score = Of(audience);

        Assert.Equal((status, percent), (score.Status, score.Percent));
        Assert.Equal(limit, score.Limits is [var reason] ? $"plafonné par « {reason} »" : "sans plafond");
    }

    [Then(@"^ce statut est gardé jusqu'au (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) pour les (agents|humains), il manque (\d+) points?$")]
    public void TheGrace(string day, string time, string audience, int missing) =>
        Assert.Equal(new GraceViewModel(At(day, time), missing), Of(audience).Grace);

    [Then("^aucun statut n'est à confirmer$")]
    public void NoGrace() => Assert.Equal((null, null), (Read.Agents.Grace, Read.Humans.Grace));

    [Then("^le statut pour les agents n'est pas à confirmer$")]
    public void NoGraceForTheAgents() => Assert.Null(Read.Agents.Grace);

    [Then(@"^le statut de (.+ API) est à confirmer jusqu'au (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) pour les (agents|humains) seuls$")]
    public void ToConfirm(string api, string day, string time, string audience)
    {
        var score = Assert.Single(Assert.IsType<ContractScoresViewModel>(list).Scores, score => score.Api == api);
        Assert.Equal(audience == "agents" ? (At(day, time), null) : (null, At(day, time)), (score.Agents.KeptUntil, score.Humans.KeptUntil));
    }

    [Then(@"^la note est celle de la version (\S+), calculée le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public void TheScoreIsOf(string version, string day, string time) => Assert.Equal((version, At(day, time)), (Read.Version, Read.ScoredAt));

    [Then("^il ne lit les points d'aucun critère$")]
    public void NoCriterion() => Assert.Equal((null, null), (Read.Agents.Criteria, Read.Humans.Criteria));

    [Then("^il lit les points de chaque famille :$")]
    public void TheFamilies(Table expected) => Assert.Equal(
        (FamiliesOf(expected, "agents"), FamiliesOf(expected, "humains")),
        (Families(Read.Agents), Families(Read.Humans)));

    [Then("^elle lit les points de chaque critère :$")]
    public void TheCriteria(Table expected)
    {
        Assert.Equal(ColumnOf(expected, "agents"), Lines(Read.Agents));
        Assert.Equal(ColumnOf(expected, "humains").Order(StringComparer.Ordinal), Lines(Read.Humans).Order(StringComparer.Ordinal));
    }

    [Then(@"^elle lit les points de (\d+) critères pour les agents et de (\d+) pour les humains$")]
    public void AsManyCriteria(int agents, int humans) => Assert.Equal((agents, humans), (Read.Agents.Criteria?.Count, Read.Humans.Criteria?.Count));

    [Then(@"^elle lit « (\S+) : (\d+) / (\d+) » pour les (agents|humains)$")]
    public void OneCriterion(string criterion, int earned, int possible, string audience) => Assert.Equal(
        (earned, possible),
        (Of(audience).Criteria ?? []).Where(line => line.Criterion == criterion).Select(line => (line.Earned, line.Possible)).Single());

    [Then(@"^elle ne lit pas « (\S+) » pour les (agents|humains)$")]
    public void NotJudged(string criterion, string audience) => Assert.DoesNotContain(Of(audience).Criteria ?? [], line => line.Criterion == criterion);

    [Then("^elle lit d'abord quoi corriger :$")]
    public void TheFirstImprovements(Table expected) => Assert.Equal(Expected(expected), Improvements().Take(expected.RowCount));

    [Then("^elle lit plus loin quoi corriger :$")]
    public void OtherImprovements(Table expected)
    {
        var written = Improvements();
        var places = Expected(expected).ConvertAll(written.IndexOf);
        Assert.DoesNotContain(-1, places);
        Assert.Equal(places.Order(), places);
    }

    [Then("^elle ne lit rien à corriger$")]
    public void NothingToImprove() => Assert.Empty(Improvements());

    [Then("^il ne lit pas quoi corriger$")]
    public void NoImprovement() => Assert.Null(Read.Improvements);

    [Then("^elle lit ce qui est trop lourd pour un agent :$")]
    public void TheOverloads(Table expected) => Assert.Equal(
        expected.Rows.Select(row => string.Join(" | ", row.Values)),
        Overloads(Read.Overloads).SelectMany(line => line.Operations.Select(one => $"{line.Correction} | {line.Count} | {one.Operation} | {Written(one)}")));

    [Then("^elle lit que rien n'est trop lourd pour un agent$")]
    public void NoOverload() => Assert.Empty(Overloads(Read.Overloads));

    [Then("^il ne lit pas ce qui est trop lourd pour un agent$")]
    public void OverloadsWithheld() => Assert.Null(Read.Overloads);

    [Then("^ce contrat est trop lourd pour un agent :$")]
    public void TheOverloadsOfTheAppraisal(Table expected) => Assert.Equal(
        expected.Rows.Select(row => (row["correction"], row["combien"])),
        Appraised.Overloads.Select(line => (line.Correction, line.Count.ToString(CultureInfo.InvariantCulture))));

    [Then("^ce contrat n'a rien de trop lourd pour un agent$")]
    public void NoOverloadInTheAppraisal() => Assert.Empty(Appraised.Overloads);

    private static IReadOnlyList<OverloadViewModel> Overloads(IReadOnlyList<OverloadViewModel>? read) => Assert.IsAssignableFrom<IReadOnlyList<OverloadViewModel>>(read);

    private static string Written(HeavyOperationViewModel heavy) => heavy switch
    {
        { Sent: { } sent } => $"{sent.Fields} champs, {sent.Levels} niveaux",
        { Received: { } list } => $"{list.RowTokens} tokens par ligne, {list.TooManyRows} lignes de trop, {(list.Maximum is { } most ? most + " au maximum" : "sans maximum")}, {list.SuggestedMaximum} conseillées",
        _ => string.Empty,
    };

    [Then("^(?:il|elle) lit pourquoi la note a bougé :$")]
    public void TheMoves(Table expected) => Assert.Equal(
        expected.Rows.Select(row => string.Join(" | ", row.Values)),
        Read.Moves.Select(move => $"{move.At:yyyy-MM-dd HH:mm} | {move.Version} | {move.Cause} | {Written(move.Agents)} | {Written(move.Humans)}"));

    [Then("^elle lit les critères qui ont bougé :$")]
    public void TheMovedCriteria(Table expected)
    {
        var move = Assert.Single(Read.Moves);
        Assert.Equal(ColumnOf(expected, "agents"), Written(move.Agents.Criteria));
        Assert.Equal(ColumnOf(expected, "humains"), Written(move.Humans.Criteria));
    }

    [Then("^il ne lit pas quels critères ont bougé$")]
    public void NoMovedCriterion() => Assert.All(Read.Moves, move => Assert.Equal((null, null), (move.Agents.Criteria, move.Humans.Criteria)));

    [Then("^la note n'a jamais bougé$")]
    [Then("^il ne lit aucune raison pour laquelle la note a bougé$")]
    public void NoMove() => Assert.Empty(Read.Moves);

    [Then("^(?:il|elle) ne lit aucune note$")]
    public void NoScore() => Assert.Null(read);

    [Then("^la lecture de la note lui est refusée$")]
    public void Refused() => Assert.IsType<NotAnInternalUserException>(refusal);

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private ContractScoreViewModel Read => read ?? throw new InvalidOperationException("No score was read.");

    private AudienceScoreViewModel Of(string audience) => audience == "agents" ? Read.Agents : Read.Humans;

    private Task<ContractScoreViewModel?> ReadAsync(string api, IUserAuthorization person) =>
        new ReadContractScoreUseCase(scores, Readers(), Published(), person).HandleAsync(new ReadContractScoreQuery(new ApiName(api)), Stop);

    private Task<ContractScoresViewModel> ListAsync(IUserAuthorization person) =>
        new ReadContractScoresUseCase(scores, Contributions(), Readers(), Published(), person).HandleAsync(new ReadContractScoresQuery(), Stop);

    private ContributionStore Contributions() => new(new ApiDocumentFiles(shared.FullName, ContributionStore.Folder));

    private CatalogueScoreReaders Readers() => new(new ApiReaders(new VisibleKeptCatalogue(sources, new FileVisibilityJournal(shared.FullName))));

    private static string Written(AudienceMoveViewModel move) => $"{Written(move.From)} → {Written(move.To)}";

    private static string Written(StandingViewModel standing) => $"{standing.Earned} / {standing.Possible} {standing.Status}";

    private static IEnumerable<string> Written(IReadOnlyList<CriterionMoveViewModel>? criteria) =>
        Assert.IsAssignableFrom<IReadOnlyList<CriterionMoveViewModel>>(criteria)
            .Select(move => $"{move.Criterion} {move.From.Earned} / {move.From.Possible} → {move.To.Earned} / {move.To.Possible}");

    private static string Written(AudienceStatusViewModel status) => $"{status.Status} {status.Percent} %";

    private CatalogueScorableContracts Published() => new(new KeptContracts(sources, texts), new AgentCardStates(Cards()));

    private void Import(ApiIdentity api, ApiOwner owner, string contract)
    {
        List(api, ApiProtocol.Rest, owner);
        held[api] = TextOf(contract);
    }

    private void List(ApiIdentity api, ApiProtocol protocol, ApiOwner owner) =>
        entries.Add(new CatalogueEntry(new ServedApi(api, protocol), new ApiImport(owner, new ImportDate(null))));

    private void Change(ApiIdentity api, string change)
    {
        if (change.StartsWith("avec ses champs décrits", StringComparison.Ordinal))
        {
            held[api] = Told().Replace(held[api], "$1type: $2\n$1description: Told in words.").Replace("info:\n", "info:\n  contact: { email: api@example.test }\n  license: { name: MIT }\n", StringComparison.Ordinal);
            return;
        }

        if (change.StartsWith("avec un maximum", StringComparison.Ordinal))
        {
            held[api] = held[api]
                .Replace("maximum: 1000 }", "maximum: 100 }", StringComparison.Ordinal)
                .Replace("name: limit, in: query, schema: { type: integer }", "name: limit, in: query, schema: { type: integer, maximum: 50 }", StringComparison.Ordinal)
                .Replace("{ type: array, items: { $ref: \"#/components/schemas/Shipment\" } }", "{ type: array, maxItems: 50, items: { $ref: \"#/components/schemas/Shipment\" } }", StringComparison.Ordinal)
                .Replace("schema: { $ref: \"#/components/schemas/NewShipment\" }", "schema: { $ref: \"#/components/schemas/Shipment\" }", StringComparison.Ordinal);
            return;
        }

        var (before, after) = change switch
        {
            "sans clé d'idempotence" => ("Idempotency-Key", "X-Trace"),
            "avec une référence cassée" => ("  schemas:\n", "  schemas:\n    Unused: { allOf: [{ $ref: '#/components/schemas/Nowhere' }] }\n"),
            "avec un contact" => ("info:\n", "info:\n  contact: { email: api@example.test }\n"),
            "avec un commentaire" => ("openapi:", "# reviewed\nopenapi:"),
            _ => ("url: https:", "url: http:"),
        };
        Assert.Contains(before, held[api], StringComparison.Ordinal);
        held[api] = held[api].Replace(before, after, StringComparison.Ordinal);
    }

    /// <summary>The type of each field, after which it is described.</summary>
    [GeneratedRegex("^( +)type: (string|number|integer)$", RegexOptions.Multiline)]
    private static partial Regex Told();

    private static string TextOf(string contract) => File.ReadAllText(Path.Combine(Contracts, contract));

    private static List<string> Expected(Table table) =>
        [.. table.Rows.Select(row => $"{row["critère"]} {row["agents"]} {row["humains"]} {row["combien"]} {row["où"]}")];

    /// <summary>What the person reads to improve, each with its first three places.</summary>
    private List<string> Improvements() =>
        [.. (Read.Improvements ?? throw new InvalidOperationException("No improvement was read."))
            .Select(line => $"{line.Criterion} +{line.Agents} +{line.Humans} {line.Count} {string.Join(", ", line.Places.Take(3))}")];

    private static IEnumerable<string> ColumnOf(Table table, string audience) =>
        table.Rows.Where(row => row[audience].Length > 0).Select(row => row["critère"] + " " + row[audience]);

    private static string FamiliesOf(Table table, string audience) =>
        Sorted(table.Rows.Where(row => row[audience].Length > 0).Select(row => row["famille"] + " " + row[audience]));

    private static string Families(AudienceScoreViewModel score) =>
        Sorted(score.Families.Select(line => $"{line.Family} {line.Earned} / {line.Possible}"));

    private static string Sorted(IEnumerable<string> lines) => string.Join(", ", lines.Order(StringComparer.Ordinal));

    private static IEnumerable<string> Lines(AudienceScoreViewModel score) =>
        (score.Criteria ?? []).Select(line => $"{line.Criterion} {line.Earned} / {line.Possible}");

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>The contracts Microcks holds; none for one it does not give.</summary>
    private sealed class HeldContracts(Dictionary<ApiIdentity, string> held) : IDesignImportedContractTexts, IDesignEventOperations, IDesignEventContracts
    {
        public ValueTask<PublishedImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult(held.TryGetValue(api, out var text) ? new PublishedImportedContractText("contract.yaml", text) : null);

        public ValueTask<IReadOnlyList<string>> OperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<string>>(["SEND quotes"]);

        public ValueTask<PublishedImportedContractText?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) => TextOfAsync(api, cancellationToken);
    }

    /// <summary>The real reading, which fails as no reading should on one text.</summary>
    private sealed class FailingReadings : IContractReadingsGateway
    {
        internal const string Text = "a contract nobody foresaw";

        internal const string Unforeseeable = "a contract the reader alone refuses";

        /// <summary>How many times a contract was read to be scored.</summary>
        internal int Count { get; private set; }

        public ContractToScore? Read(string content, CancellationToken cancellationToken)
        {
            Count++;
            return content == Text ? throw new InvalidOperationException("unforeseen") : ContractScoresModule.Readings().Read(content, cancellationToken);
        }

        public ContractFlaw Flaw(string content) => content == Unforeseeable ? new ContractFlaw(null, null) : ContractScoresModule.Readings().Flaw(content);
    }
}
