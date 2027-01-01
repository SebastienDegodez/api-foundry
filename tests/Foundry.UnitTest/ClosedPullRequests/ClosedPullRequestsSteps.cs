using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.ClosedPullRequests;

/// <summary>Bindings of closed-pull-requests.feature: openings announced to the handler that remembers them, then closed on a forge that says which ones it closed.</summary>
[Binding]
public sealed class ClosedPullRequestsSteps
{
    private static readonly ApiName Cart = new("cart-api");
    private static readonly RepositoryBranch Main = RepositoryBranch.Of(Forge.GitHub, "payments/cart-api", "main");

    private readonly InMemoryOpenedPullRequests pullRequests = new();
    private readonly ClosingForge forge = new();
    private readonly List<Exception> refusals = [];
    private readonly Dictionary<string, PullRequestKind> kinds = [];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Given(@"^la pull request (\d+), ouverte par (\S+) depuis une proposition de cart-api$")]
    public Task OpenedFromAProposal(string number, string space) => Announced(space, new PullRequestOrigin(PullRequestKind.Proposal, Cart), number, new PullRequestPin(number, new MergeCommit("a1b2c3d")));

    [Given(@"^la pull request (\d+), ouverte par (\S+) sur son dossier$")]
    public Task OpenedOnTheFolder(string number, string space) => Announced(space, new PullRequestOrigin(PullRequestKind.TeamFolder, null), number, new PullRequestPin(number, new MergeCommit("a1b2c3d")));

    [Given(@"^la pull request (\d+), ouverte par (\S+) sur ses réglages$")]
    public Task OpenedOnTheSettings(string number, string space) => Announced(space, new PullRequestOrigin(PullRequestKind.TeamSettings, null), number, new PullRequestPin(number, new MergeCommit("a1b2c3d")));

    [Given(@"^la pull request (\d+), ouverte par (\S+) sans que la forge donne son numéro$")]
    public Task OpenedWithoutANumber(string number, string space) => Announced(space, new PullRequestOrigin(PullRequestKind.Proposal, Cart), number, null);

    [Given(@"^la pull request (\d+) fusionnée sur la forge$")]
    public void Merged(string number) => forge.Merged.Add(number);

    [When(@"^.+, (Contributrice de|Lecteur de|Lecteur à qui cart-api est confiée dans|Administratrice de|Agent de) (\S+), ferme la pull request (\d+) de (\S+)$")]
    public Task Closes(string role, string space, string number, string asked) => CloseAsync(role, space, number, asked, kinds.GetValueOrDefault(number));

    [When(@"^.+, (Contributrice de) (\S+), ferme la pull request (\d+) de (\S+) à l'adresse des propositions$")]
    public Task ClosesAmongProposals(string role, string space, string number, string asked) => CloseAsync(role, space, number, asked, PullRequestKind.Proposal);

    private async Task CloseAsync(string role, string space, string number, string asked, PullRequestKind kind)
    {
        var user = role switch
        {
            "Lecteur de" => SignedInUser.ReaderOf(space),
            "Lecteur à qui cart-api est confiée dans" => SignedInUser.ReaderGiven(Cart, space),
            "Administratrice de" => SignedInUser.ManagerOf(space),
            "Agent de" => SignedInUser.AgentOf(new TeamSpaceId(space), [new TeamSpaceId(space)]),
            _ => SignedInUser.MemberOf(space),
        };
        var refused = await Record.ExceptionAsync(() => new ClosePullRequestUseCase(pullRequests, forge, user)
            .HandleAsync(new ClosePullRequestCommand(new TeamSpaceId(asked), kind, PullRequestId.Of(AddressOf(number))), Token));
        if (refused is not null)
        {
            refusals.Add(refused);
        }
    }

    [Then(@"^la forge ferme la pull request (\d+)$")]
    public void Closed(string number)
    {
        NoneRefused();
        var closed = Assert.Single(forge.Closed);
        Assert.Equal(new PullRequestLocation(new PullRequestBranches(Main, BranchOf(number)), AddressOf(number), new PullRequestPin(number, new MergeCommit("a1b2c3d"))), closed);
    }

    [Then(@"^la forge ne ferme rien$")]
    public void NoneClosed() => Assert.Empty(forge.Closed);

    [Then(@"^aucune fermeture n'est refusée$")]
    public void NoneRefused() => Assert.Empty(refusals);

    [Then(@"^la fermeture est refusée : la pull request (\d+) est fusionnée$")]
    public void RefusedOnceMerged(string number) => Assert.Equal(AddressOf(number), Assert.IsType<PullRequestMergedException>(Assert.Single(refusals)).Address);

    [Then(@"^la fermeture est refusée : (\S+) n'a pas ouvert la pull request (\d+)$")]
    public void RefusedAsUnknown(string space, string number) =>
        Assert.Equal((space, PullRequestId.Of(AddressOf(number))), Assert.IsType<PullRequestNotFoundException>(Assert.Single(refusals)) is var unknown ? (unknown.TeamSpace.Value, unknown.PullRequest) : default);

    [Then(@"^la fermeture est refusée : il manque « API : Modifier » dans (\S+)$")]
    public void RefusedToAReader(string space) => Assert.Equal(space, Assert.IsType<ReaderMayNotChangeException>(Assert.Single(refusals)).TeamSpace);

    [Then(@"^la fermeture est refusée : il manque « Contexte d'équipe : Gérer » dans (\S+)$")]
    public void RefusedToWhoDoesNotManage(string space) => Assert.Equal(space, Assert.IsType<ContextManagementMissingException>(Assert.Single(refusals)).TeamSpace);

    [Then(@"^la fermeture est refusée : (\S+) n'est pas son espace$")]
    public void RefusedElsewhere(string space) => Assert.Equal(space, Assert.IsType<NotATeamSpaceMemberException>(Assert.Single(refusals)).TeamSpace);

    [Then(@"^la fermeture est refusée : une personne doit le faire$")]
    public void RefusedToAnAgent() => Assert.IsType<ReviewNeedsAPersonException>(Assert.Single(refusals));

    private Task Announced(string space, PullRequestOrigin origin, string number, PullRequestPin? pin)
    {
        kinds[number] = origin.Kind;
        return new RememberOpenedPullRequestHandler(pullRequests)
            .HandleAsync(new PullRequestOpened(new TeamSpaceId(space), origin, Main, new OpenedPullRequest(AddressOf(number), BranchOf(number), pin)), Token);
    }

    private static BranchName BranchOf(string number) => new("foundry/change-" + number);

    private static Uri AddressOf(string number) => new("https://github.com/payments/cart-api/pull/" + number);

    private sealed class InMemoryOpenedPullRequests : IOpenedPullRequestsGateway
    {
        private readonly Dictionary<(TeamSpaceId, PullRequestId), TeamPullRequest> opened = [];

        public Task RememberAsync(TeamSpaceId teamSpaceId, TeamPullRequest pullRequest, CancellationToken cancellationToken)
        {
            opened[(teamSpaceId, PullRequestId.Of(pullRequest.Location.Address()))] = pullRequest;
            return Task.CompletedTask;
        }

        public Task<TeamPullRequest?> FindAsync(TeamSpaceId teamSpaceId, PullRequestId id, CancellationToken cancellationToken) =>
            Task.FromResult(opened.GetValueOrDefault((teamSpaceId, id)));
    }

    /// <summary>A forge that closes every pull request a step did not say merged.</summary>
    private sealed class ClosingForge : IPullRequestMergesGateway
    {
        public HashSet<string> Merged { get; } = [];

        public List<PullRequestLocation> Closed { get; } = [];

        public ValueTask<bool> CloseAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken)
        {
            if (Merged.Contains(pullRequest.Pin().Number))
            {
                return ValueTask.FromResult(false);
            }

            Closed.Add(pullRequest);
            return ValueTask.FromResult(true);
        }

        public ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
