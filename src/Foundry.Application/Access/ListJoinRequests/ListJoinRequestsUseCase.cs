using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Lists the requests that wait for an answer of the person (A2.11): those of the team spaces they administer; for an administrator of the
/// instance, all of them, told which have no administrator of their own. Anyone may ask: whoever administers nothing reads none.
/// </summary>
public sealed class ListJoinRequestsUseCase(IJoinRequestJournalGateway journal, IJoinableSpaces joinable, IUserAuthorization authorization)
{
    public async Task<JoinRequestsViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        if (!authorization.AdministersTheInstance() && authorization.AdministeredTeamSpaces().Count == 0)
        {
            return new JoinRequestsViewModel(Answerable: false, []);
        }

        var requests = await journal.ReadAsync(cancellationToken);
        var known = await joinable.ReadAsync(cancellationToken);
        return new JoinRequestsViewModel(Answerable: true,
            [.. requests.Waiting().Select(asked => (Asked: asked, asked.Change.Request.Wish.Space)).Where(one => SpaceMembers.AreManagedBy(authorization, one.Space))
                .Select(one => JoinRequestViewModel.Of(one.Asked, known.NameOf(one.Space), requests.HasNoAdministrator(one.Space)))]);
    }
}
