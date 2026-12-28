using Foundry.Application.Shared;
namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadConsumerNoticesQuery"/> (FR-303, Q3): the notices kept for the team space, the most recent first.
/// Reading never reads the catalogue, the traffic nor another team space.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ReadConsumerNoticesUseCase(IKeptConsumerNoticesGateway notices, IUserAuthorization user)
{
    public async Task<ConsumerNoticesViewModel> HandleAsync(ReadConsumerNoticesQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpace);
        return new([.. (await notices.NoticesOfAsync(query.TeamSpace, cancellationToken)).MostRecentFirst().Select(notice => ConsumerNoticeViewModel.Of(notice, query.TeamSpace))]);
    }
}
