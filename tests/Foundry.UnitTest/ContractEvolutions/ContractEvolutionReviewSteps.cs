using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.Proposal;
using Foundry.UnitTest.TeamContext;
using Microsoft.Extensions.Configuration;
using Reqnroll;

// Bindings of contract-evolution-review.feature (FR-204, NFR-02) at the use-case level: an agent proposes, a person of the owner team accepts or
// rejects, and each team reads what it may. The contract of the repository is found and read by the real reader, the pull request has its real words;
// the forge, the evolutions kept and who owns the API are in memory.
namespace Foundry.UnitTest.ContractEvolutions;

[Binding]
[Scope(Tag = "contract-evolution-review")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ContractEvolutionReviewSteps : IDisposable
{
    private static readonly TeamSpaceId Owner = new("payments-team");
    private static readonly TeamSpaceId Checkout = new("checkout-team");
    private static readonly ApiName Payments = new("acme-payments");
    private static readonly Uri PullRequest = new("https://github.com/payments/apis/pull/1");

    private readonly KeptEvolutions kept = new();
    private readonly Repository repository = new();
    private readonly Ownership ownership = new();
    private readonly Inbox forge = new();
    private readonly ScriptedDeliveryChecks checks = new();
    private readonly InMemoryContractChangeJournal journal = new();
    private readonly PublishedEvents events = new();
    private readonly FixedDecisionClock clock = new();
    private readonly List<EvolutionId> proposed = [];
    private RepositoryName allowed = Repository.Name;
    private Exception? refusal;

    private readonly CancellationTokenSource page = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Given(@"^le dépôt de payments-team contient « (\S+) » :$")]
    public void TheRepository(string path, string text) => repository.Files = [(path, text.ReplaceLineEndings("\n") + "\n")];

    [Given(@"^l'agent de Karim a proposé « (.+) » devient « (.+) », parce que « (.+) »$")]
    public Task HeProposed(string before, string after, string reason) => ProposeAsync("Karim", Checkout, reason, new ContractEdit(before, after));

    [Given(@"^l'agent de Karim a proposé ensuite « ([^»]+) » devient « ([^»]+) »$")]
    public Task HeProposedThen(string before, string after) => ProposeAsync("Karim", Checkout, "besoin de checkout", new ContractEdit(before, after));

    [Given(@"^l'agent de Karim a proposé ensuite « (.+) » devient « (.+) », et « (.+) » devient « (.+) »$")]
    public Task HeProposedBoth(string first, string firstAfter, string second, string secondAfter) =>
        ProposeAsync("Karim", Checkout, "besoin de checkout", new ContractEdit(first, firstAfter), new ContractEdit(second, secondAfter));

    [Given(@"^l'agent de Karim a proposé ensuite un changement, avec une clé AWS dans sa raison$")]
    public Task HeWroteAKey() => ProposeAsync("Karim", Checkout, "x-api-key: AKIAIOSFODNN7EXAMPLE", new ContractEdit("FRAUD", "FRAUDE"));

    [Given(@"^l'agent de Lina, de orders-team, a proposé « (.+) » devient « (.+) »$")]
    public Task LinaProposed(string before, string after) => ProposeAsync("Lina", new TeamSpaceId("orders-team"), "besoin d'orders", new ContractEdit(before, after));

    [Given(@"^l'agent de Karim a proposé au même instant (\d+) autres changements$")]
    public async Task HeProposedAtOnce(int others)
    {
        var now = clock.Now();
        foreach (var value in Enumerable.Range(1, others))
        {
            clock.Set(now.AddMinutes(-1));
            await ProposeAsync("Karim", Checkout, "besoin de checkout", new ContractEdit("FRAUD", $"V{value}"));
        }
    }

    [Given(@"^checkout-team a 20 propositions en revue pour acme-payments$")]
    public async Task TwentyInReview()
    {
        foreach (var value in Enumerable.Range(1, 19))
        {
            await ProposeAsync("Karim", Checkout, "besoin de checkout", new ContractEdit("FRAUD", $"V{value}"));
        }
    }

    [Given(@"^depuis, dans le fichier du dépôt, « (.+) » est devenu « (.+) »$")]
    public void TheFileChanged(string before, string after)
    {
        var (path, text) = repository.Files[0];
        Assert.Contains(Written(before), text, StringComparison.Ordinal);
        repository.Files = [(path, text.Replace(Written(before), Written(after), StringComparison.Ordinal))];
    }

    [Given(@"^le fichier du dépôt a les fins de ligne de Windows$")]
    public void WindowsLineEnds() => TheFileChanged("\\n", "\r\n");

    [Given(@"^depuis, le fichier du dépôt est un schéma GraphQL d'acme-payments$")]
    public void GraphQl() =>
        repository.Files = [("apis/payments.graphql", "# microcksId: acme-payments : 2.3.0\ntype Query {\n  reasons: [String!]!\n}\n")];

    [Given(@"^payments-team ne déclare aucun dépôt$")]
    public void NoRepository() => repository.Declared = false;

    [Given(@"^le contrat n'est plus que dans Microcks$")]
    public void OnlyInMicrocks() => repository.Source = PublishedContractSources.Microcks;

    [Given(@"^le fichier du dépôt est celui d'une autre API$")]
    public void AnotherApi() => TheFileChanged("acme-payments", "acme-refunds");

    [Given(@"^GitHub ne répond pas$")]
    public void NoForge() => repository.Silent = true;

    [Given(@"^le fichier du dépôt n'est plus du YAML$")]
    public void NotYaml() => TheFileChanged("paths: {}", "paths: \"oubli");

    [Given(@"^les réglages de payments-team ne permettent pas ce dépôt$")]
    public void NotAllowed() => allowed = new(Forge.GitHub, "payments/web");

    [Given(@"^le contrat changé ne passe pas les vérifications$")]
    public void AFailedCheck() => checks.Finds(DeliveryCheck.OpenapiValid, new CheckFinding(default, "apis/payments.yaml", "refusé"));

    [Given(@"^le dépôt contient aussi « (\S+) », la version 1\.0\.0 d'acme-payments$")]
    public void AnotherVersion(string path) => repository.Files = [(path, repository.Files[0].Text.Replace("2.3.0", "1.0.0", StringComparison.Ordinal)), .. repository.Files];

    [Given(@"^Foundry ne garde pas la décision au moment où Inès, de payments-team, accepte la proposition$")]
    public async Task NotKept()
    {
        kept.Full = true;
        await DecideAsync("accepte", proposed[0], Owner, SignedInUser.MemberOf(Owner.Value));
        Assert.IsType<IOException>(refusal);
        kept.Full = false;
    }

    public void Dispose() => page.Dispose();

    [Given(@"^Inès ferme la page au moment où GitHub ouvre la pull request$")]
    public void ThePageCloses() => forge.Opening = page.Cancel;

    [Given(@"^le fichier du dépôt commence par une marque d'encodage$")]
    public void AByteOrderMark() => TheFileChanged("openapi:", "\uFEFFopenapi:");

    [Given(@"^le dépôt a déjà la branche du changement, sans pull request$")]
    public void TheBranchAlone() => forge.BranchAlone = true;

    [Given(@"^Inès, de payments-team, (accepte|rejette) la proposition$")]
    [When(@"^Inès, de payments-team, (accepte|rejette) la proposition$")]
    public Task InesDecides(string action) => DecideAsync(action, proposed[0], Owner, SignedInUser.MemberOf(Owner.Value));

    [When(@"^Inès, de payments-team, rejette la première proposition$")]
    public Task InesRejectsTheFirst() => InesDecides("rejette");

    [When(@"^Inès, de payments-team, accepte la dernière proposition$")]
    public Task InesAcceptsTheLast() => DecideAsync("accepte", proposed[^1], Owner, SignedInUser.MemberOf(Owner.Value));

    [When(@"^Inès, de payments-team, rejette la proposition parce que « (.+) »$")]
    public Task InesRejectsBecause(string reason) => DecideAsync("rejette", proposed[0], Owner, SignedInUser.MemberOf(Owner.Value), reason);

    [When(@"^Inès, de payments-team, (accepte|rejette) une proposition qui n'existe pas$")]
    public Task InesDecidesNothing(string action) => DecideAsync(action, new EvolutionId(new string('0', 64)), Owner, SignedInUser.MemberOf(Owner.Value));

    [When(@"^Léa, qui se dit de payments-team, accepte une proposition qui n'existe pas$")]
    public Task LeaDecidesNothing() => DecideAsync("accepte", new EvolutionId(new string('0', 64)), Owner, SignedInUser.MemberOf("orders-team"));

    [When(@"^Paul, de checkout-team, (accepte|rejette) la proposition$")]
    public Task PaulDecides(string action) => DecideAsync(action, proposed[0], Checkout, SignedInUser.MemberOf(Checkout.Value));

    [When(@"^Omar, lecteur de payments-team, (accepte|rejette) la proposition$")]
    public Task OmarDecides(string action) => DecideAsync(action, proposed[0], Owner, SignedInUser.ReaderOf(Owner.Value));

    [When(@"^l'agent d'Inès, (accepte|rejette) la proposition$")]
    public Task HerAgentDecides(string action) => DecideAsync(action, proposed[0], Owner, SignedInUser.AgentOf(Owner, [Owner]));

    [When(@"^Léa, qui se dit de payments-team, (accepte|rejette) la proposition$")]
    public Task LeaDecides(string action) => DecideAsync(action, proposed[0], Owner, SignedInUser.MemberOf("orders-team"));

    [When(@"^acme-payments passe à ([a-z-]+)$")]
    public void AnotherOwner(string team) => ownership.Owner = new TeamSpaceId(team);

    [When(@"^l'agent de Karim propose encore un changement$")]
    public Task OneMore() => ProposeAsync("Karim", Checkout, "besoin de checkout", new ContractEdit("FRAUD", "ENCORE"));

    [When(@"^l'agent de Karim propose de nouveau la première$")]
    public async Task TheFirstAgain()
    {
        await ProposeAsync("Karim", Checkout, "checkout doit rembourser les doubles débits", new ContractEdit("[CUSTOMER_REQUEST, FRAUD]", "[CUSTOMER_REQUEST, FRAUD, DUPLICATE]"));
        Assert.Equal(proposed[0], proposed[^1]);
    }

    [When(@"^Paul, de checkout-team, demande les propositions envoyées par orders-team$")]
    public async Task HeAsksThoseOfAnotherTeam() => refusal = await Record.ExceptionAsync(() => new ListSentEvolutionsUseCase(kept, SignedInUser.MemberOf(Checkout.Value))
        .HandleAsync(new ListSentEvolutionsQuery(new TeamSpaceId("orders-team")), Token));

    [When(@"^Paul, de checkout-team, demande où en est une proposition d'orders-team$")]
    public async Task HeAsksForOneOfAnotherTeam() => refusal = await Record.ExceptionAsync(() => new RetrieveSentEvolutionUseCase(kept, SignedInUser.MemberOf(Checkout.Value))
        .HandleAsync(new RetrieveSentEvolutionQuery(new TeamSpaceId("orders-team"), proposed[0]), Token));

    [Then(@"^une pull request est ouverte sur payments/apis, depuis main, avec « (\S+) » :$")]
    public void OnePullRequest(string path, string text)
    {
        Assert.Null(refusal);
        var delivery = Assert.Single(forge.Opened);
        Assert.Equal(new RepositoryBranch(Repository.Name, new BranchName("main")), delivery.Base());
        var file = Assert.Single(delivery.Files());
        Assert.Equal((path, text.ReplaceLineEndings("\n") + "\n"), (file.Path, file.Content));
    }

    [Then(@"^son titre est « (.+) »$")]
    public void ItsTitle(string title) => Assert.Equal(title, Assert.Single(forge.Opened).Description().Title.Value);

    [Then(@"^son texte dit « (.+) »$")]
    public void ItsBody(string text) => Assert.Contains(text, Assert.Single(forge.Opened).Description().Body.Value, StringComparison.Ordinal);

    [Then(@"^la pull request change « (\S+) »$")]
    public void ItChanges(string path)
    {
        Assert.Null(refusal);
        Assert.Equal(path, Assert.Single(Assert.Single(forge.Opened).Files()).Path);
    }

    [Then(@"^le fichier de la pull request ne change que la ligne 5, et garde les fins de ligne de Windows$")]
    public void OnlyLine5()
    {
        Assert.Null(refusal);
        var before = repository.Files[0].Text.Split("\r\n");
        before[4] = "reasons: [CUSTOMER_REQUEST, FRAUD, DUPLICATE]";
        Assert.Equal(string.Join("\r\n", before), Assert.Single(Assert.Single(forge.Opened).Files()).Content);
    }

    [Then(@"^le fichier de la pull request commence encore par cette marque$")]
    public void TheMarkStays()
    {
        Assert.Null(refusal);
        Assert.StartsWith("\uFEFFopenapi:", Assert.Single(Assert.Single(forge.Opened).Files()).Content, StringComparison.Ordinal);
    }

    [Then(@"^aucune pull request n'est ouverte$")]
    public void NoPullRequest() => PullRequests(0);

    [Then(@"^(\d+) pull request est ouverte$")]
    public void PullRequests(int opened) => Assert.Equal(opened, forge.Opened.Count);

    [Then(@"^2 pull requests sont ouvertes, qui nomment dans l'ordre (\S+) et (\S+)$")]
    public void EachItsOwn(string first, string second)
    {
        Assert.Null(refusal);
        Assert.Collection(forge.Opened.Select(opened => opened.Description().Body.Value),
            body => Assert.Contains($"`{first}`", body, StringComparison.Ordinal), body => Assert.Contains($"`{second}`", body, StringComparison.Ordinal));
    }

    [Then(@"^la décision est refusée : « (\w+) »$")]
    [Then(@"^la lecture est refusée : « (\w+) »$")]
    public void Refused(string reason) => Assert.Equal(reason, refusal?.Message);

    [Then(@"^([a-z-]+) lit la proposition « (\w+) »$")]
    public async Task TheOwnerReads(string team, EvolutionState state) => Assert.Equal(state, (await OwnedAsync(team, proposed[0])).State);

    [Then(@"^payments-team lit la dernière proposition « (\w+) »$")]
    public async Task TheOwnerReadsTheLast(EvolutionState state) => Assert.Equal(state, (await OwnedAsync(Owner.Value, proposed[^1])).State);

    [Then(@"^payments-team lit la proposition « PullRequestOpened », décidée par Inès de payments-team, avec le lien de la pull request$")]
    public async Task TheOwnerReadsTheLink()
    {
        Assert.Null(refusal);
        var evolution = await OwnedAsync(Owner.Value, proposed[0]);
        Assert.Equal(EvolutionState.PullRequestOpened, evolution.State);
        Assert.Equal(new EvolutionDecision(Ines(), new EvolutionOutcome(new PullRequestAddress(PullRequest.ToString()), DecisionReason.None())), evolution.Decision);
    }

    [Then(@"^payments-team lit la proposition « Rejected », décidée par Inès de payments-team, parce que « (.+) »$")]
    public Task TheOwnerReadsWhy(string reason) => ReadsRejectedAsync(Owner.Value, reason);

    [Then(@"^refunds-team lit la proposition « Rejected », décidée par Inès de payments-team, sans raison$")]
    public Task TheNextOwnerReadsNoReason() => ReadsRejectedAsync("refunds-team", "");

    [Then(@"^checkout-team lit sa proposition « PullRequestOpened », avec le lien de la pull request$")]
    public async Task HeReadsTheLink()
    {
        var sent = Assert.Single(await SentAsync(Checkout));
        Assert.Equal((EvolutionState.PullRequestOpened, new PullRequestAddress(PullRequest.ToString())), (sent.State, sent.PullRequest));
        Assert.Equal((ApiIdentity.Of("acme-payments", "2.3.0"), "checkout doit rembourser les doubles débits"), (sent.Sent.Api, sent.Sent.Reason));
        Assert.Equal(sent, await AnsweredAsync());
    }

    [Then(@"^checkout-team lit sa proposition « Rejected », sans lien$")]
    public async Task HeReadsNoLink()
    {
        var sent = Assert.Single(await SentAsync(Checkout));
        Assert.Equal((EvolutionState.Rejected, null), (sent.State, sent.PullRequest));
    }

    [Then(@"^« (.+) » n'est dans rien de ce que checkout-team lit$")]
    public async Task TheReasonIsNotThere(string reason)
    {
        Assert.DoesNotContain(reason, string.Join('\n', await SentAsync(Checkout)), StringComparison.Ordinal);
        Assert.DoesNotContain(reason, (await AnsweredAsync()).ToString(), StringComparison.Ordinal);
    }

    [Then(@"^([a-z-]+) lit ses propositions dans l'ordre : (.+)$")]
    public async Task ReadsInThisOrder(string team, string states) =>
        Assert.Equal(states.Split(", ").Select(Enum.Parse<EvolutionState>), (await SentAsync(new TeamSpaceId(team))).Select(sent => sent.State));

    [Then(@"^payments-team n'a encore rien proposé$")]
    public async Task NothingSent() => Assert.Empty(await SentAsync(Owner));

    [Then(@"^checkout-team lit ses propositions dans le même ordre, même rangées autrement$")]
    public async Task ReadsInTheSameOrder()
    {
        var read = (await SentAsync(Checkout)).Select(sent => sent.Sent.Id).ToArray();
        kept.Reverse();
        Assert.Equal(5, read.Length);
        Assert.Equal(read, (await SentAsync(Checkout)).Select(sent => sent.Sent.Id));
    }

    [Then(@"^checkout-team a 20 propositions en revue$")]
    public async Task TwentyStillInReview()
    {
        Assert.Null(refusal);
        Assert.Equal(20, (await SentAsync(Checkout)).Count(sent => sent.State == EvolutionState.InReview));
    }

    [Then(@"^son agent lit qu'elle est « (\w+) »$")]
    public async Task ItsAgentReads(EvolutionState state) => Assert.Equal(state, (await AnsweredAsync()).State);

    [Then(@"^le journal de payments-team garde l'ouverture de la pull request par Inès, et l'annonce$")]
    public void TheOpeningIsKept()
    {
        var delivered = Assert.Single(journal.Deliveries(Owner));
        Assert.Equal(new ChangedContract(ContractChange.Evolution, new DocumentPath("apis/payments.yaml")), delivered.Changed);
        Assert.Equal(new ContractChangeDelivered.DeliveredBy(new PullRequestAddress(PullRequest.ToString()), Ines().Stamp), delivered.Delivered);
        var branch = Assert.Single(forge.Opened).Branch();
        Assert.True(delivered.Opens(ContractChange.Evolution, proposed[0].Value, proposed[0].Value));
        Assert.Equal(branch, delivered.Opening?.Branch);
        var origin = new PullRequestOrigin(PullRequestKind.ContractEvolution, new ApiName("acme-payments"));
        Assert.Equal(new PullRequestOpened(Owner, origin, forge.Opened[0].Base(), new OpenedPullRequest(PullRequest, branch)), Assert.Single(events.Published));
    }

    private static string Written(string text) => text.Replace("\\n", "\n", StringComparison.Ordinal);

    private DecidingTeam Ines() => new(Owner, new DecisionStamp(new Reviewer("Inès"), clock.Now()));

    private async Task ReadsRejectedAsync(string team, string reason)
    {
        Assert.Null(refusal);
        var evolution = await OwnedAsync(team, proposed[0]);
        Assert.Equal((EvolutionState.Rejected, new EvolutionDecision(Ines(), new EvolutionOutcome(null, new DecisionReason(reason)))), (evolution.State, evolution.Decision));
    }

    private async Task<ContractEvolutionViewModel> OwnedAsync(string team, EvolutionId id) =>
        Assert.Single((await new ListContractEvolutionsUseCase(ownership, kept, SignedInUser.ReaderOf(team)).HandleAsync(new ListContractEvolutionsQuery(new TeamSpaceId(team)), Token)).Evolutions,
            evolution => evolution.Id == id);

    private Task<ValueList<SentEvolutionViewModel>> SentAsync(TeamSpaceId team) =>
        new ListSentEvolutionsUseCase(kept, SignedInUser.ReaderOf(team.Value)).HandleAsync(new ListSentEvolutionsQuery(team), Token);

    private Task<SentEvolutionViewModel> AnsweredAsync() =>
        new RetrieveSentEvolutionUseCase(kept, SignedInUser.MemberOf(Checkout.Value)).HandleAsync(new RetrieveSentEvolutionQuery(Checkout, proposed[0]), Token);

    private async Task ProposeAsync(string person, TeamSpaceId team, string reason, params ContractEdit[] edits)
    {
        var command = new ProposeContractEvolutionCommand(new EvolutionAuthor(team, new ProposingAgent(person, "claude-code")), Payments, new EvolutionRequest(reason, [.. edits]));
        await new ProposeContractEvolutionUseCase(new CatalogueEvolvedContracts(repository, Identities()), kept, clock, SignedInUser.MemberOf(team.Value)).HandleAsync(command, Token);
        proposed.Add(command.Id);
        clock.Set(clock.Now().AddMinutes(1));
    }

    private async Task DecideAsync(string action, EvolutionId id, TeamSpaceId space, SignedInUser user, string reason = "")
    {
        var reviewer = new Reviewer("Inès");
        var contracts = new RepositoryEvolvedContracts(ownership, repository, repository, Identities());
        refusal = await Record.ExceptionAsync(() => action == "accepte"
            ? new AcceptContractEvolutionUseCase(kept, new EvolutionPullRequestContent(contracts, new MessagesContractEvolutionWording()), Sources(user), forge,
                new ContractChangeJournal(journal, clock, TraceDoubles.SilentContractChangeLog(), events)).HandleAsync(new AcceptContractEvolutionCommand(space, id, reviewer), page.Token)
            : new RejectContractEvolutionUseCase(ownership, kept, clock, user).HandleAsync(new RejectContractEvolutionCommand(space, id, reviewer, new DecisionReason(reason)), Token));
    }

    private ContractChangeSources Sources(SignedInUser user)
    {
        var settings = AdminBindings.Settings(_ => new AllowedRepositories([allowed]));
        var bindings = AdminBindings.SameAs(settings);
        return new(new GovernedCompatibility(new ContractCompatibilities(Shapes())), new RepositoryReads(new TeamRepositoryReads(settings, bindings)), new EnglishLanguages(), checks, user);
    }

    private static ContractIdentities Identities() => new(Shapes());

    private static ContractShapesByKind Shapes() => ContractShapesByKind.From(new ConfigurationBuilder().Build());

    /// <summary>The repository of payments-team, and the catalogue, which holds what it held when the agent read it.</summary>
    private sealed class Repository : IDesignTeamContracts, ITeamSpaceContracts, IWrittenContracts
    {
        public static readonly RepositoryName Name = new(Forge.GitHub, "payments/apis");
        private string? read;

        public IReadOnlyList<(string Path, string Text)> Files { get; set; } = [];

        public string Source { get; set; } = PublishedContractSources.Git;

        public bool Silent { get; set; }

        /// <summary>Whether the team space declares it and its administrator binds it: Test design reads no other.</summary>
        public bool Declared { get; set; } = true;

        public ValueTask<PublishedTeamContracts> TeamContractsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new PublishedTeamContracts(Silent ? [] : [.. Files.Select(file => new PublishedTeamContract(Source, file.Path, file.Text, ApiOwner.Of([teamSpaceId])))],
                Silent ? [PublishedContractSources.Git] : [PublishedContractSources.Microcks], Declared && !Silent ? Name : null, AssignedApis.None));

        public ValueTask<DeclaredContractFiles?> DeclaredFilesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<DeclaredContractFiles?>(new DeclaredContractFiles(Name, new ContractFilePattern("**/*.yaml")));

        public ValueTask<PublishedRepositoryContract?> ContractAtAsync(TeamSpaceId teamSpaceId, string artifact, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<WrittenContract> InForceAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
            Task.FromResult(new WrittenContract(ApiIdentity.Of(api.Value, "2.3.0"), read ??= Files[0].Text));
    }

    private sealed class Ownership : IApisOfTeamSpace
    {
        public TeamSpaceId Owner { get; set; } = ContractEvolutionReviewSteps.Owner;

        public Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ApiName>>(space == Owner ? [Payments] : []);
    }

    /// <summary>The evolutions kept, each read anew as from a store.</summary>
    private sealed class KeptEvolutions : IContractEvolutionRepository
    {
        private readonly List<ContractEvolution> evolutions = [];

        public bool Full { get; set; }

        public void Reverse() => evolutions.Reverse();

        public Task AddAsync(ContractEvolution evolution, CancellationToken cancellationToken)
        {
            evolutions.Add(evolution);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<ContractEvolution>> AboutAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) =>
            Read(evolution => apis.Contains(evolution.File().Subject.Api.Name));

        public Task<IReadOnlyList<ContractEvolution>> ProposedByAsync(TeamSpaceId space, CancellationToken cancellationToken) => Read(evolution => evolution.IsProposedBy(space));

        public Task SaveAsync(ContractEvolution evolution, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Full)
            {
                throw new IOException("the disk is full");
            }

            evolutions[evolutions.FindIndex(former => former.Id == evolution.Id)] = evolution;
            return Task.CompletedTask;
        }

        private Task<IReadOnlyList<ContractEvolution>> Read(Func<ContractEvolution, bool> which) => Task.FromResult<IReadOnlyList<ContractEvolution>>(
            [.. evolutions.Where(which).Select(evolution => new ContractEvolution(evolution.Id, new EvolutionReview(evolution.File(), evolution.Decision())))]);
    }

    /// <summary>The pull requests of the forge, one at most for a branch.</summary>
    private sealed class Inbox : IPullRequestForgeGateway
    {
        public List<Foundry.Domain.Proposal.PullRequestDelivery> Opened { get; } = [];

        public bool BranchAlone { get; set; }

        public Action Opening { get; set; } = () => { };

        public ValueTask<OpenedPullRequest> OpenAsync(Foundry.Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken)
        {
            Opening();
            cancellationToken.ThrowIfCancellationRequested();
            if (BranchAlone || Opened.Exists(former => former.Branch() == delivery.Branch()))
            {
                throw new PullRequestBranchExistsException(delivery.Branch());
            }

            Opened.Add(delivery);
            return ValueTask.FromResult(new OpenedPullRequest(PullRequest, delivery.Branch()));
        }

        public ValueTask<Uri?> AddressOfAsync(RepositoryName repository, BranchName head, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Opened.Exists(former => former.Base().Repository == repository && former.Branch() == head) ? PullRequest : null);
    }

    private sealed class EnglishLanguages : IPullRequestLanguagesGateway
    {
        public ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Language.English);
    }
}
