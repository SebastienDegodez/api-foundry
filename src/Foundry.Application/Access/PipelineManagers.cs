using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Who decides which pipelines read the contract of an API, and reads them (EP-007). Takes its ports as arguments.</summary>
internal static class PipelineManagers
{
    /// <summary>
    /// The name of the person who signed in to the web page. A partner is refused with <see cref="NotAnInternalUserException"/>; a personal token, an
    /// agent and a pipeline with <see cref="WebSignInRequiredException"/>, whatever the rights they carry.
    /// </summary>
    internal static string PersonOf(IUserAuthorization authorization, IPersonSignedIn signedIn)
    {
        authorization.RequireInternalUser();
        return (signedIn.Read() ?? throw new WebSignInRequiredException()).Person.Standing.Login;
    }

    /// <summary>
    /// The team spaces that own this API and for which the caller manages it. None of them is refused: with <see cref="ApiManagementMissingException"/>
    /// for a member of a team that owns it, with <see cref="PipelinesReservedException"/> for anyone else, whether the API exists or not.
    /// </summary>
    internal static async Task<IReadOnlyList<TeamSpaceId>> RequireManagedAsync(IPipelineSources sources, IUserAuthorization authorization, ApiName api, CancellationToken cancellationToken)
    {
        if (await OwnersAmongAsync(sources, authorization.ManageableTeamSpaces(api), api, cancellationToken) is { Count: > 0 } managed)
        {
            return managed;
        }

        throw await OwnersAmongAsync(sources, authorization.TeamSpaces(), api, cancellationToken) is [var owner, ..]
            ? new ApiManagementMissingException(owner.Value)
            : new PipelinesReservedException(api);
    }

    /// <summary>Those of these team spaces that own this API now.</summary>
    internal static async Task<IReadOnlyList<TeamSpaceId>> OwnersAmongAsync(IPipelineSources sources, IReadOnlyList<TeamSpaceId> spaces, ApiName api, CancellationToken cancellationToken)
    {
        var owners = new List<TeamSpaceId>();
        foreach (var space in spaces)
        {
            if ((await sources.OwnedByAsync(space, cancellationToken)).Contains(api))
            {
                owners.Add(space);
            }
        }

        return owners;
    }
}
