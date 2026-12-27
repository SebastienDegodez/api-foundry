using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The trusted pipelines (EP-007), but those of the APIs deleted from the catalogue now (A2.9): such a pipeline is one nobody authorised, refused
/// before its forge is asked anything, and no list nor journal shows it. <paramref name="journal"/> stays whole, so that it reads again, or stays
/// revoked, once its API is restored.
/// </summary>
internal sealed class PipelinesWithoutDeletedApis(ITrustedPipelinesGateway journal, IDeletedApis deletions) : ITrustedPipelinesGateway
{
    public async Task<TrustedPipelines> ReadAsync(CancellationToken cancellationToken)
    {
        var deleted = await deletions.DeletedAsync(cancellationToken);
        return (await journal.ReadAsync(cancellationToken)).Except(deleted);
    }
}
