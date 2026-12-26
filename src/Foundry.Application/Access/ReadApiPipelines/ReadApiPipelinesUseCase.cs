using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="ReadApiPipelinesQuery"/> (EP-007): for a member of a team that owns the API, whatever their role (« API: Read »), and for an
/// administrator of the instance. Anyone else is told nothing, whether the API exists or not; nor is an administrator of a private API of another team,
/// which shows no pipeline, as an API that does not exist. Adding and revoking are offered to whom the commands accept.
/// </summary>
public sealed class ReadApiPipelinesUseCase(IPipelineTrustJournalGateway journal, IPipelineSources sources, IPersonSignedIn signedIn, IUserAuthorization authorization)
{
    public async Task<TrustedPipelinesViewModel> HandleAsync(ReadApiPipelinesQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var administers = authorization.AdministersTheInstance();
        if (!administers && !await OwnsAsync(authorization.TeamSpaces(), query.Api, cancellationToken))
        {
            return TrustedPipelinesViewModel.NotTheirs;
        }

        var manages = signedIn.Read() is not null && (administers || await OwnsAsync(authorization.ManageableTeamSpaces(query.Api), query.Api, cancellationToken));
        var hidden = await sources.HiddenFromAsync(authorization.TeamSpaces(), cancellationToken);
        var held = (await journal.ReadAsync(cancellationToken)).With(await sources.SdksAsync(cancellationToken)).About(query.Api).Except(hidden);
        return await TrustedPipelinesViewModel.OfAsync(held, sources, manages, cancellationToken);
    }

    private async Task<bool> OwnsAsync(IReadOnlyList<TeamSpaceId> spaces, ApiName api, CancellationToken cancellationToken) =>
        (await PipelineManagers.OwnersAmongAsync(sources, spaces, api, cancellationToken)).Count > 0;
}
