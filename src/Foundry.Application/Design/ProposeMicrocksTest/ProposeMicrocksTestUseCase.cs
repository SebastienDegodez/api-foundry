using Foundry.Application.Shared;

using Foundry.Application.Design.Published;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ProposeMicrocksTestQuery"/> (E2.10, principles 5 and 7): the operation must diverge in an API the
/// team space sees now (<see cref="DivergenceNotFoundException"/> otherwise, §11 Isolation), and Microcks must hold the
/// service of that API (<see cref="MicrocksServiceNotFoundException"/> otherwise). Foundry proposes the test and the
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
        var diverges = (await TrafficReads.Of(sources).ListedAsync(query.TeamSpaceId, cancellationToken)).Apis
            .Where(listed => listed.ApiName == api.Name.Value && listed.ApiVersion == api.Version.Value)
            .SelectMany(listed => listed.Operations)
            .Any(listed => listed.Operation == operation);
        if (!diverges)
        {
            throw new DivergenceNotFoundException(operation);
        }

        var service = await services.ServiceOfAsync(api, cancellationToken) ?? throw new MicrocksServiceNotFoundException(api.DisplayName());
        return new MicrocksTestProposalViewModel(
            api.Name.Value, api.Version.Value, operation, service.Identifier, service.TestLauncher.ToString(), false);
    }
}
