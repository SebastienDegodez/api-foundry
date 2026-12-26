using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="RestoreApiCommand"/> (A2.9, principle 7): for an administrator of the instance alone, asked before what they typed is
/// read. An API that Microcks holds no more is restored all the same; one they must not be told of is refused as one that is not deleted, so
/// that its name is never told. The partners that will read it again are read while the journal records the decision, and must all have been
/// told. From the next request on, the API is back in the version the last pass kept, with its team, its partners, its masks and its
/// visibility, which the deletion never touched.
/// </summary>
public sealed class RestoreApiUseCase(IApiDeletionJournalGateway journal, IDeletableApisGateway apis, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(RestoreApiCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var api = new ApiName(command.Api ?? string.Empty);
        var teams = authorization.TeamSpaces();
        var trace = new ApiDeletionTrace(command.Person, clock.GetUtcNow());
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.Id, async (held, token) =>
        {
            var known = await apis.ReadAsync(token);
            if (known.HiddenFrom(teams, held).Contains(api))
            {
                throw new ApiNotDeletedException(api);
            }

            return held.Restore(api, known.OwnerOf(api), new OutsideReaders(known.ReadersOf(api), command.Told), trace);
        }, budget.Token);
    }
}
