using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The examples a replay is written from (A2.9): Microcks is said not to answer for an API deleted now, so that the pass proposes nothing to
/// the repository of its team and keeps its replays as they were, until it is restored.
/// </summary>
internal sealed class ReplayExamplesWithoutDeleted(IReplayExamplesGateway examples, IDeletedApis deletions) : IReplayExamplesGateway
{
    public async ValueTask<IReadOnlyList<ReplayableExample>> ExamplesOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await IsDeletedAsync(api.Name, cancellationToken) ? throw new CatalogueMicrocksUnavailableException() : await examples.ExamplesOfAsync(api, cancellationToken);

    /// <summary>Whether it is deleted, or may be: nothing is proposed either while the journal of the deletions cannot be read.</summary>
    private async Task<bool> IsDeletedAsync(ApiName api, CancellationToken cancellationToken)
    {
        try
        {
            return (await deletions.DeletedAsync(cancellationToken)).Contains(api);
        }
        catch (DeletedApisUnreadableException)
        {
            return true;
        }
    }
}
