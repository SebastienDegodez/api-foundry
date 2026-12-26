using Foundry.Application.Shared;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="RetrieveApiClaimQuery"/> (A4.9): for a member of the team space, its readers included, who read how the claim stands and
/// change nothing. An API the person is not told of answers as one nobody claimed.
/// </summary>
public sealed class RetrieveApiClaimUseCase(IApiClaimJournalGateway journal, IApiClaimSources sources, IUserAuthorization authorization)
{
    public async Task<ApiClaimViewModel> HandleAsync(RetrieveApiClaimQuery query, CancellationToken cancellationToken)
    {
        var (space, api) = query;
        authorization.RequireTeamMember(space);
        var claims = await journal.ReadAsync(cancellationToken);
        var apis = (await sources.ApisAsync(cancellationToken)).SeenBy(authorization.TeamSpaces());
        if (apis.Of(api) is not { } held)
        {
            return ApiClaimViewModel.None;
        }

        var last = claims.ReadBy(new ApiAssignment(api, space), apis);
        var decides = sources.Person() is not null && authorization.ChangeableTeamSpaces().Contains(space);
        var waits = last?.Standing.Outcome is ApiClaimOutcome.Waiting;
        return new ApiClaimViewModel(decides && !waits && held.Owner.IsCommon(), decides && waits, last is null ? null : LastApiClaimViewModel.Of(last));
    }
}
