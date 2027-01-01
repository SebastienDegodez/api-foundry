using Foundry.Application.Shared;

using Foundry.Application.Design.Published;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ProposeMicrocksTestQuery"/> (E2.10, principles 5 and 7): the operation must diverge in an API the
/// team space sees now (<see cref="DivergenceNotFoundException"/> otherwise, §11 Isolation), and Microcks must hold the
/// service of that API (<see cref="MicrocksServiceNotFoundException"/> otherwise, and for the name of an API private to others, A5.3). Foundry proposes the test and the
/// address of Microcks' test launcher for that service; it never runs it, and the contract is left as it is.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ProposeMicrocksTestUseCase(ITrafficDesignSources sources, IMicrocksServicesGateway services, IUserAuthorization user)
{
    public async ValueTask<MicrocksTestProposalViewModel> HandleAsync(ProposeMicrocksTestQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var api = query.Api;
        var operation = query.Operation.Value;
        var observed = await TrafficReads.Of(sources).ObservedAsync(query.TeamSpaceId, cancellationToken);
        var diverges = FieldDivergenceLists.Listed(query.TeamSpaceId, observed).Apis
            .Where(listed => listed.ApiName == api.Name.Value && listed.ApiVersion == api.Version.Value)
            .SelectMany(listed => listed.Operations)
            .Any(listed => listed.Operation == operation);
        if (!diverges)
        {
            throw new DivergenceNotFoundException(operation);
        }

        // Asked for a hidden name too: a Microcks that does not answer would otherwise tell it from another name.
        var held = await services.ServiceOfAsync(api, cancellationToken);
        var service = observed.Read.Hidden.Contains(api.Name) || held is null ? throw new MicrocksServiceNotFoundException(api.DisplayName()) : held;
        return new MicrocksTestProposalViewModel(
            api.Name.Value, api.Version.Value, operation, service.Identifier, service.TestLauncher.ToString(), false);
    }
}
