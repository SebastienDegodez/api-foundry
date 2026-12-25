using Foundry.UnitTest.Authorization;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Proposals;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.TeamContext;

namespace Foundry.UnitTest.TeamFolderEditing;

/// <summary>
/// The no-secret check of E1.10 on every team folder change (E5.3, E4.2): a dictionary edit carrying a token, or a pull
/// request text naming one, is blocked before any pull request is prepared; a credential in a team dictionary, the team's
/// own test data, is only flagged: the preview shows it and the pull request still opens, its body warning the reviewers.
/// </summary>
public sealed class TeamFolderSecretTests
{
    private static readonly TeamSpaceId Team = new("payments-team");
    private const string Logins = "user.password:\n  - <password>\n";
    private static readonly RepositoryName OrderApi = new(Forge.GitHub, "payments/order-api");
    private static readonly string Token = "ghp_" + new string('a', 36);

    private readonly InMemoryTeamFolderTexts folder = new();

    [Fact]
    public async Task ATokenInTheEditedDictionaryIsBlocked()
    {
        folder.Dictionary(Team, "pastry-names.csv", "name\nEclair\n");

        await Assert.ThrowsAsync<DeliveryBlockedException>(() => Preview(new Wording("Modifier")).HandleAsync(new PreviewTeamFolderChangeQuery(Team,
            new DictionaryEdit("pastry-names.csv", "name\nEclair\n" + Token + "\n"), new Reviewer("claire")), TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task ATokenInThePullRequestTextIsBlockedAndACleanChangeIsPreviewed()
    {
        folder.Dictionary(Team, "pastry-names.csv", "name\nEclair\n");
        DictionaryEdit edit = new("pastry-names.csv", "name\nEclair\nParis-Brest\n");

        await Assert.ThrowsAsync<DeliveryBlockedException>(
            () => Preview(new Wording(Token)).HandleAsync(new PreviewTeamFolderChangeQuery(Team, edit, new Reviewer("claire")), TestContext.Current.CancellationToken).AsTask());
        Assert.Equal(".foundry/dictionaries/pastry-names.csv", (await Preview(new Wording("Modifier"))
            .HandleAsync(new PreviewTeamFolderChangeQuery(Team, edit, new Reviewer("claire")), TestContext.Current.CancellationToken)).Path);
    }

    [Fact]
    public async Task ACredentialInTheEditedDictionaryIsFlaggedAndThePreviewCarriesTheFlag()
    {
        folder.Dictionary(Team, "test-logins.yaml", Logins);

        var preview = await Preview(new Wording("Modifier")).HandleAsync(new PreviewTeamFolderChangeQuery(Team,
            new DictionaryEdit("test-logins.yaml", Logins + "  - Test1234!\n"), new Reviewer("claire")), TestContext.Current.CancellationToken);

        Assert.Equal([new CheckIssue("SecretSuspected", ".foundry/dictionaries/test-logins.yaml", "password")], preview.Flags);
        Assert.Equal("Modifié dans Foundry par claire\n\nAttention : .foundry/dictionaries/test-logins.yaml (password)", preview.Body);
    }

    [Fact]
    public async Task EachFlagWarnsTheReviewersOnALineOfItsOwn()
    {
        folder.Dictionary(Team, "test-logins.yaml", Logins);

        var preview = await Preview(new Wording("Modifier")).HandleAsync(new PreviewTeamFolderChangeQuery(Team,
            new DictionaryEdit("test-logins.yaml", "user.password:\n  - Test1234!\nheader.authorization:\n  - Basic dXNlcjpwYXNz\n"),
            new Reviewer("claire")), TestContext.Current.CancellationToken);

        Assert.Equal("Modifié dans Foundry par claire\n\n" + string.Join("\n",
            preview.Flags.Select(flag => "Attention : " + flag.Path + " (" + flag.Detail + ")")), preview.Body);
        Assert.Equal(2, preview.Flags.Count);
    }

    [Fact]
    public async Task ACleanChangeCarriesNoFlagAndItsBodyNoWarning()
    {
        folder.Dictionary(Team, "test-logins.yaml", Logins);

        var preview = await Preview(new Wording("Modifier")).HandleAsync(new PreviewTeamFolderChangeQuery(Team,
            new DictionaryEdit("test-logins.yaml", Logins + "  - ${PASSWORD}\n"), new Reviewer("claire")), TestContext.Current.CancellationToken);

        Assert.Empty(preview.Flags);
        Assert.Equal("Modifié dans Foundry par claire", preview.Body);
    }

    [Fact]
    public async Task AFlaggedDictionaryChangeStillOpensItsPullRequestWithTheWarning()
    {
        folder.Dictionary(Team, "test-logins.yaml", Logins);
        RecordingPullRequestForge forge = new();

        await Open(forge).HandleAsync(new OpenTeamFolderPullRequestCommand(Team, new TeamFolderChangeId(new DictionaryEdit("test-logins.yaml", Logins + "  - Test1234!\n"),
            RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main")), new Reviewer("claire")), TestContext.Current.CancellationToken);

        Assert.Single(forge.Opened());
        Assert.Equal("Modifié dans Foundry par claire\n\nAttention : .foundry/dictionaries/test-logins.yaml (password)",
            forge.Opened()[0].Description().Body.Value);
    }

    // Only a dictionary a person writes is relaxed: a value observed in traffic promoted into a dictionary of passwords is
    // still refused, before any pull request is prepared
    [Fact]
    public async Task ATrafficValuePromotedIntoAPasswordDictionaryIsStillBlocked()
    {
        folder.Dictionary(Team, "test-logins.yaml", "user.pwd:\n  - <password>\n");
        RecordingPullRequestForge forge = new();
        DictionaryAddition fromTraffic = new("test-logins.yaml", "hunter2");

        var previewed = await Assert.ThrowsAsync<DeliveryBlockedException>(() => Preview(new Wording("Modifier"))
            .HandleAsync(new PreviewTeamFolderChangeQuery(Team, fromTraffic, new Reviewer("claire")), TestContext.Current.CancellationToken).AsTask());
        await Assert.ThrowsAsync<DeliveryBlockedException>(() => Open(forge).HandleAsync(new OpenTeamFolderPullRequestCommand(Team,
            new TeamFolderChangeId(fromTraffic, RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main")), new Reviewer("claire")), TestContext.Current.CancellationToken));

        Assert.Equal(["SecretFound"], previewed.Failed()[0].Findings.Select(finding => finding.Reason.Code()));
        Assert.Empty(forge.Opened());
    }

    private PreviewTeamFolderChangeUseCase Preview(ITeamFolderWording wording) =>
        new(TeamFolderReads.Of(folder), new French(), wording, Contributor.OfTheTeam);

    private OpenTeamFolderPullRequestUseCase Open(RecordingPullRequestForge forge) =>
        new(new OpenTeamFolderSources(AdminBindings.DeclaredAndBound(AdminBindings.Settings(_ => new AllowedRepositories([OrderApi]))),
                new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoOwners())), new French(), Contributor.OfTheTeam),
            TeamFolderReads.Of(folder), new Wording("Modifier"), forge, new Foundry.UnitTest.Proposal.PublishedEvents());

    private sealed class NoOwners : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => ValueTask.FromResult(RepositoryOwners.None());
    }

    private sealed class French : IPullRequestLanguagesGateway
    {
        public ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Language.French);

    }

    private sealed class Wording(string title) : ITeamFolderWording
    {
        public string Title(Language language, string path) => title + " " + path;

        public string Body(Language language, string author, int addedLines, int removedLines) => "Modifié dans Foundry par " + author;

        public string Flagged(Language language, string path, string kind) => "Attention : " + path + " (" + kind + ")";
    }
}
