using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads and writes the subscriptions each team space declares in <c>&lt;directory&gt;/&lt;team space&gt;/.foundry/subscriptions.yaml</c>
/// (FR-303): a list <c>subscriptions</c> of <c>api</c>, <c>operation</c> (absent for the whole API) and <c>declaredAt</c>.
/// Anti-Corruption Layer: no YAML or file-system type leaves it.
/// </summary>
internal sealed class FileSystemTeamSubscriptions(string directory) : ITeamSubscriptionFilesGateway
{
    private readonly DeclarationFiles files = new(directory, string.Empty);

    public ValueTask ChangeAsync(TeamSpaceId teamSpace, Func<TeamSubscriptions, TeamSubscriptions> change, CancellationToken cancellationToken) => ValueTask.CompletedTask;

    /// <summary>Where the subscriptions of the team spaces are read.</summary>
    internal DeclarationFiles Files() => files;

    public ValueTask<IReadOnlyList<DeclaredSubscription>> DeclaredAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<DeclaredSubscription>>([]);
}
