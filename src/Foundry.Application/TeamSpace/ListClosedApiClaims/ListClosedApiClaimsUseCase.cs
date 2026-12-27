using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="ListClosedApiClaimsQuery"/> (A2.2): for whoever had a role in a team space archived since, who no longer enters it and
/// still reads what became of its claim. An API the person is not told of answers as one nobody claimed.
/// </summary>
public sealed class ListClosedApiClaimsUseCase(IKeptApiClaimsGateway journal, IApiClaimSources sources, IFormerTeamSpaces former, IUserAuthorization authorization)
{
    public async Task<ClosedApiClaimsViewModel> HandleAsync(ListClosedApiClaimsQuery query, CancellationToken cancellationToken)
    {
        var spaces = await former.ReadAsync(cancellationToken);
        if (spaces.Count == 0)
        {
            return new ClosedApiClaimsViewModel([]);
        }

        var claims = await journal.ReadAsync(cancellationToken);
        var apis = (await sources.ApisAsync(cancellationToken)).SeenBy(authorization.TeamSpaces());
        return new ClosedApiClaimsViewModel(apis.Of(query.Api) is null ? [] : [.. spaces.SelectMany(space => ClosedOf(claims, new ApiAssignment(query.Api, space), apis))]);
    }

    private static IEnumerable<ClosedApiClaimViewModel> ClosedOf(ApiClaims claims, ApiAssignment wanted, ApiProvenances apis)
    {
        if (claims.ReadBy(wanted, apis) is { Standing: { Outcome: ApiClaimOutcome.ClosedByArchiving } closed })
        {
            yield return ClosedApiClaimViewModel.Of(wanted.Space, closed);
        }
    }
}
