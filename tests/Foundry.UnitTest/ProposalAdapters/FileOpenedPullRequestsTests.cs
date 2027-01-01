using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>What only the file mode may do wrong with the pull requests opened: leave the folder of the team space. The rest is StoresContractTests.</summary>
public sealed class FileOpenedPullRequestsTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamPullRequest Opened = new(new PullRequestOrigin(PullRequestKind.TeamFolder, null), new PullRequestLocation(
        new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main"), new BranchName("foundry/7f3a9c2e")),
        new Uri("https://github.com/payments/order-api/pull/7"), new PullRequestPin("7", new MergeCommit("a1b2c3d"))));

    private readonly string folder = Directory.CreateTempSubdirectory("opened-pull-requests-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public async Task An_identifier_that_looks_like_a_path_stays_in_the_folder_of_the_team_space()
    {
        var token = TestContext.Current.CancellationToken;
        await new FileOpenedPullRequests(folder).RememberAsync(new TeamSpaceId("claims-team"), Opened, token);
        var ofAnother = Path.GetFileNameWithoutExtension(Assert.Single(Directory.GetFiles(Path.Combine(folder, "claims-team", "opened-pull-requests"))));
        Directory.CreateDirectory(Path.Combine(folder, Payments.Value, "opened-pull-requests"));

        Assert.Null(await new FileOpenedPullRequests(folder).FindAsync(Payments, new PullRequestId("../../claims-team/opened-pull-requests/" + ofAnother), token));
    }

    [Fact]
    public async Task A_linked_folder_is_neither_read_nor_written()
    {
        var token = TestContext.Current.CancellationToken;
        var elsewhere = Path.Combine(folder, "elsewhere");
        await new FileOpenedPullRequests(elsewhere).RememberAsync(Payments, Opened, token);
        var store = Path.Combine(folder, "store");
        Directory.CreateDirectory(store);
        Directory.CreateSymbolicLink(Path.Combine(store, Payments.Value), Path.Combine(elsewhere, Payments.Value));
        var pullRequests = new FileOpenedPullRequests(store);

        Assert.Null(await pullRequests.FindAsync(Payments, PullRequestId.Of(Opened.Location.Address()), token));
        await Assert.ThrowsAsync<IOException>(() => pullRequests.RememberAsync(Payments, Opened, token));
    }
}
