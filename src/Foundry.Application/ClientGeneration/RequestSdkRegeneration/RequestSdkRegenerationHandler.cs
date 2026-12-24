using Foundry.Domain.ClientGeneration;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Reacts to <see cref="SdkContractImported"/> (EP-007 AC-01, AC-04): starts the CI of the SDK repository with the repository and
/// the commit of the contract, when it has something to regenerate (<c>SdkRepositoryState.ShouldRegenerate</c>). A forge that
/// does not answer or refuses fails the handler, which the publisher logs; the import stays, and the scheduled check of the
/// repository catches it up.
/// </summary>
public sealed class RequestSdkRegenerationHandler(ISdkRepositoriesGateway repositories, ISdkRepositoryStatesGateway states, ISdkRegenerationsGateway regenerations)
    : IDomainEventHandler<SdkContractImported>
{
    public async Task HandleAsync(SdkContractImported domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        if ((await repositories.ReadAsync(cancellationToken)).Serving(domainEvent.Target) is not { } given)
        {
            return;
        }

        var state = await states.StateOfAsync(given, cancellationToken);
        if (state.ShouldRegenerate(given.Repository, domainEvent.Revision.Version))
        {
            await regenerations.RequestAsync(given, domainEvent.Revision, cancellationToken);
        }
    }
}
