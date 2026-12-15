using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.FirstLaunch;

/// <summary>
/// The team space reads the files of a branch through Test design's published query: the adapter translates the plain record
/// into its own <see cref="BranchFiles"/> and the forge's refusal into its own <see cref="RepositoryFilesUnavailableException"/> (E5.6).
/// </summary>
public sealed class DesignBranchFilesTests
{
    private static readonly RepositoryBranch Main = new(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new BranchName("main"));

    [Fact]
    public async Task The_files_of_a_branch_are_translated_from_the_published_record()
    {
        var files = await new DesignBranchFiles(new Published(new PublishedRepositoryFiles(["openapi.yaml"], true)))
            .FilesOnAsync(Main, TestContext.Current.CancellationToken);

        Assert.Equal(["openapi.yaml"], files?.Paths);
        Assert.True(files?.Truncated);
    }

    [Fact]
    public async Task A_branch_the_forge_does_not_know_has_no_files()
    {
        Assert.Null(await new DesignBranchFiles(new Published(null)).FilesOnAsync(Main, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_forge_that_does_not_answer_is_the_team_space_s_own_refusal()
    {
        var refusal = await Assert.ThrowsAsync<RepositoryFilesUnavailableException>(
            async () => await new DesignBranchFiles(new Published(null, new RepositoryUnavailableException(Forge.GitHub)))
                .FilesOnAsync(Main, TestContext.Current.CancellationToken));

        Assert.Equal(Forge.GitHub, refusal.Forge);
        Assert.IsType<RepositoryUnavailableException>(refusal.InnerException);
    }

    private sealed class Published(PublishedRepositoryFiles? answer, Exception? refusal = null) : IDesignRepositoryFiles
    {
        public ValueTask<PublishedRepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) =>
            refusal is null ? ValueTask.FromResult(answer) : ValueTask.FromException<PublishedRepositoryFiles?>(refusal);
    }
}
