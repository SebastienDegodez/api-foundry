using Foundry.Application.Shared;

namespace Foundry.Application.TeamSpace;

/// <summary>Handles <see cref="ListApiClaimsQuery"/> (A4.5): for an administrator of the instance alone, asked before anything is read.</summary>
public sealed class ListApiClaimsUseCase(IApiClaimJournalGateway journal, IApiClaimSources sources, IUserAuthorization authorization)
{
    public async Task<ApiClaimsViewModel> HandleAsync(ListApiClaimsQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var claims = await journal.ReadAsync(cancellationToken);
        List<WaitingApiClaimViewModel> waiting = [];
        foreach (var claimed in claims.Waiting(await sources.ApisAsync(cancellationToken)))
        {
            waiting.Add(WaitingApiClaimViewModel.Of(claimed, await sources.PartnersOfAsync(claimed.Change.Claim.Wanted.Api, cancellationToken)));
        }

        return new ApiClaimsViewModel(waiting);
    }
}
