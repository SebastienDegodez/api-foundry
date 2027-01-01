using Foundry.UnitTest.Authorization;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.Proposal;
using Foundry.UnitTest.TeamContext;

namespace Foundry.UnitTest.TeamFolderEditing;

/// <summary>
/// The pull request of a team folder change read back (E5.3, E1.5): the command opens it and publishes its branch and
/// address, returning nothing; the query revises the edit again from the team folder, which gives the same branch, and asks
/// the forge for the pull request opened from it. None opened is <see cref="OpenedPullRequestNotFoundException"/>.
/// </summary>
public sealed class RetrieveOpenedTeamFolderPullRequestTests
{
    private static readonly TeamSpaceId Team = new("payments-team");
    private static readonly RepositoryName OrderApi = new(Forge.GitHub, "payments/order-api");
    private static readonly RepositoryBranch Main = RepositoryBranch.Of(Forge.GitHub, OrderApi.Value, "main");

    private readonly InMemoryTeamFolderTexts folder = new();
    private readonly RecordingPullRequestForge forge = new();

    [Fact]
    public async Task TheQueryReadsBackTheBranchAndTheAddressTheCommandPublished()
    {
        folder.Dictionary(Team, "pastry-names.csv", "name\nEclair\n");
        var change = new TeamFolderChangeId(new DictionaryEdit("pastry-names.csv", "name\nEclair\nOpera\n"), Main);
        PublishedEvents events = new();

        await Open(events).HandleAsync(new OpenTeamFolderPullRequestCommand(Team, change, new Reviewer("claire")), TestContext.Current.CancellationToken);
        var opened = await Retrieve().HandleAsync(new RetrieveOpenedTeamFolderPullRequestQuery(Team, change), TestContext.Current.CancellationToken);

        var published = Assert.IsType<PullRequestOpened>(Assert.Single(events.Published));
        Assert.Equal(new PullRequestOpened(Team, new PullRequestOrigin(PullRequestKind.TeamFolder, null), Main, opened), published);
        Assert.Equal(forge.Opened()[0].Branch(), opened.Branch);
        Assert.Equal("https://github.com/payments/order-api/pull/1", opened.Address.OriginalString);
    }

    [Fact]
    public async Task AChangeNoPullRequestWasOpenedForIsNotFound()
    {
        folder.Dictionary(Team, "pastry-names.csv", "name\nEclair\n");
        var change = new TeamFolderChangeId(new DictionaryEdit("pastry-names.csv", "name\nEclair\nOpera\n"), Main);

        await Assert.ThrowsAsync<OpenedPullRequestNotFoundException>(() =>
            Retrieve().HandleAsync(new RetrieveOpenedTeamFolderPullRequestQuery(Team, change), TestContext.Current.CancellationToken).AsTask());
    }

    private OpenTeamFolderPullRequestUseCase Open(PublishedEvents events) =>
        new(new OpenTeamFolderSources(AdminBindings.DeclaredAndBound(AdminBindings.Settings(_ => new AllowedRepositories([OrderApi]))),
                new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoOwners())), new English(), Contributor.OfTheTeam),
            TeamFolderReads.Of(folder), new Wording(), forge, events);

    private RetrieveOpenedTeamFolderPullRequestUseCase Retrieve() => new(TeamFolderReads.Of(folder), forge, Contributor.OfTheTeam);

    private sealed class NoOwners : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => ValueTask.FromResult(RepositoryOwners.None());
    }

    private sealed class English : IPullRequestLanguagesGateway
    {
        public ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Language.English);
    }

    private sealed class Wording : ITeamFolderWording
    {
        public string Title(Language language, string path) => "Edit " + path;

        public string Body(Language language, string author, int addedLines, int removedLines) => "Edited in Foundry by " + author;

        public string Flagged(Language language, string path, string kind) => "Warning: " + path + " (" + kind + ")";
    }
}
