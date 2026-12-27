using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="DeleteApiCommand"/> (A2.9, principle 7): for an administrator of the instance alone, asked before what they typed is
/// read. The API must be one with a contract that they may be told of, refused with <see cref="ApiNotInCatalogueException"/> otherwise. The
/// partners that read it are read while the journal records the decision, and must all have been told. From the next request on, Foundry
/// shows the API nowhere, whatever Microcks holds or imports. Nothing is written in Microcks, on a forge, nor in what the team decided of
/// the API, which a restoration finds as it was.
/// </summary>
public sealed class DeleteApiUseCase(IApiDeletionJournalGateway journal, IDeletableApisGateway apis, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(DeleteApiCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var api = new ApiName(command.Api ?? string.Empty);
        var teams = authorization.TeamSpaces();
        var trace = new ApiDeletionTrace(command.Person, clock.GetUtcNow());
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.Id, async (held, token) =>
        {
            var known = await apis.ReadAsync(token);
            if (known.HiddenFrom(teams, held).Contains(api) || known.OwnerOf(api) is not { } owner)
            {
                throw new ApiNotInCatalogueException(api);
            }

            return held.Delete(api, owner, new OutsideReaders(known.ReadersOf(api), command.Told), trace);
        }, budget.Token);
    }
}
