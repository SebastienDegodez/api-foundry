using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>Who owns a repository: no repository at all is common, and no administrator binding is read for it.</summary>
public sealed class TeamSpaceRepositoryOwnersTests
{
    [Fact]
    public async Task NoRepositoryIsCommonWithoutReadingTheBindings() =>
        Assert.Equal(ApiOwner.Common(), await new TeamSpaceRepositoryOwners(new Unread()).OwnerOfAsync(null, TestContext.Current.CancellationToken));

    private sealed class Unread : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => throw new InvalidOperationException("no binding is read without a repository");
    }
}
