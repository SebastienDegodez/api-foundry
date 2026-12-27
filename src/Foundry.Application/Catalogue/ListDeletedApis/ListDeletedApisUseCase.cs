using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ListDeletedApisQuery"/> (A2.9): for an administrator of the instance alone, the APIs with a contract they may delete,
/// those deleted, each in the version the last pass read of it, and the decisions. An API private to a team they are not in is named
/// nowhere, those of the team at the last decision still being told once Microcks holds it no more. Each comes with the partner companies that read it, or will again, to be told before the decision.
/// </summary>
public sealed class ListDeletedApisUseCase(IKeptApiDeletionsGateway journal, IDeletableApisGateway apis, IUserAuthorization authorization)
{
    public async Task<DeletedApisViewModel> HandleAsync(ListDeletedApisQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var held = await journal.ReadAsync(cancellationToken);
        var known = await apis.ReadAsync(cancellationToken);
        var hidden = known.HiddenFrom(authorization.TeamSpaces(), held);
        var kept = known.Catalogue.Without(held.Names().Union(hidden).ToHashSet());
        return new(
            [.. kept.Entries.Select(entry => entry.Api.Identity.Name).Where(api => known.WithContract(api) is not null).OrderBy(api => api.Value, StringComparer.Ordinal).Select(api => Deletable(known, api))],
            [.. held.InForce().Where(decision => !hidden.Contains(decision.Change.Api.Name)).Select(decision => Deleted(known, decision))],
            [.. held.Journal().Where(decision => !hidden.Contains(decision.Change.Api.Name)).Select(ApiDeletionDecisionViewModel.Of)]);
    }

    private static DeletableApiViewModel Deletable(DeletableApis known, ApiName api) =>
        new(api.Value, known.WithContract(api)!.Api.Identity.Version.Value, OutsideReaderViewModel.Of(known.ReadersOf(api)));

    private static DeletedApiViewModel Deleted(DeletableApis known, ApiDeletionDecision decision)
    {
        var ((_, (api, owner)), (person, at)) = decision;
        var entry = known.WithContract(api);
        return new(api.Value, entry?.Api.Identity.Version.Value, [.. (known.OwnerOf(api) ?? owner).Teams.Select(team => team.Value)], person, at, OutsideReaderViewModel.Of(known.ReadersOf(api)));
    }
}
