using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Lists the team spaces the person may ask to join, with their names alone, and where their last request for each stands (A2.10): every space
/// Foundry knows where they have no role, those they still wait an answer of, and those archived since they asked, which read « closed » (A2.2). A person whose address is not verified asks nothing, and reads
/// no name.
/// </summary>
public sealed class ListJoinableSpacesUseCase(IJoinRequestJournalGateway journal, IJoinableSpaces joinable, IPersonSignedIn signedIn, IUserAuthorization authorization)
{
    public async Task<JoinableSpacesViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        if (JoiningPerson.Of(signedIn).VerifiedAddress() is not { } address)
        {
            return new JoinableSpacesViewModel(null, []);
        }

        var known = await joinable.ReadAsync(cancellationToken);
        var requests = await journal.ReadAsync(cancellationToken);
        var asked = requests.ReadBy(address).ToDictionary(last => last.Change.Request.Wish.Space);
        var closed = requests.ClosedByArchiving(address).ToDictionary(last => last.Change.Request.Wish.Space);
        var waiting = asked.Values.Where(last => last.Standing is JoinStanding.Waiting).Select(last => last.Change.Request.Wish.Space);
        return new JoinableSpacesViewModel(address.Value,
            [.. known.Spaces.Except(authorization.TeamSpaces()).Union(waiting).Union(closed.Keys).OrderBy(space => space.Value, StringComparer.Ordinal)
                .Select(space => JoinableSpaceViewModel.Of(space, known.NameOf(space), closed.GetValueOrDefault(space) is { } lost ? MyJoinRequestViewModel.ClosedOf(lost) : MyJoinRequestViewModel.Of(asked.GetValueOrDefault(space))))]);
    }
}
