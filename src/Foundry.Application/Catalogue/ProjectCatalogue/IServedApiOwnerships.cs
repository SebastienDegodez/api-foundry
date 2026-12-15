namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: every API Microcks serves (REST, Events and GraphQL) with its protocol, its owner, its import date and its bound
/// repositories, as Test design publishes them. Read-only; the adapter translates the published records. Refused with
/// <see cref="CatalogueMicrocksUnavailableException"/> when Microcks does not answer.
/// </summary>
public interface IServedApiOwnerships
{
    ValueTask<IReadOnlyList<ServedApiOwnership>> ServedAsync(CancellationToken cancellationToken);
}
