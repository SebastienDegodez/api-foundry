using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Port: what a person of another team needs beside the journal of the claims (A4.6): what any claim reads, whether the instance lets them
/// validate (A4.7), the spaces that count for them and who outside the company would read the API again.
/// </summary>
public interface IOtherTeamClaimSources : IApiClaimSources
{
    /// <summary>Whether another team may validate, at this very moment (<see cref="IKeptOtherTeamValidationGateway.ReadAsync"/>).</summary>
    Task<OtherTeamValidation> OtherTeamValidationAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The team spaces an administrator vouched for: created, given a role (<see cref="IRecognisedSpaces"/>), bound to a repository or assigned an
    /// API. The session of the person proves none. It reads the assignments: never ask it while a claim is being validated.
    /// </summary>
    Task<IReadOnlyCollection<TeamSpaceId>> RecognisedSpacesAsync(CancellationToken cancellationToken);

    /// <summary>The rights of the person at this very moment (<see cref="IRightsReadAgain"/>).</summary>
    Task<IUserAuthorization> RightsNowAsync(CancellationToken cancellationToken);

    /// <summary>Who outside the company would read each of these APIs again (<see cref="IReadersOnceOwned"/>).</summary>
    Task<ReadersOnceOwnedOf> ReadersOnceOwnedAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken);
}
