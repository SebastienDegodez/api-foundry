using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Who answers a request to join a team space (A2.11): who manages its members (<see cref="SpaceMembers.AreManagedBy"/>). Takes its ports as arguments.</summary>
internal static class JoinAnswers
{
    /// <summary>
    /// Refuses whoever is not a person there themselves, before anything is read: a personal token, an agent or a call that does not come from the web page
    /// (<see cref="WebSignInRequiredException"/>), then an identity without a verified address, as a service account is
    /// (<see cref="AddressNotVerifiedException"/>). An answer is journaled under the name of who gave it.
    /// </summary>
    internal static void RequirePerson(IPersonSignedIn signedIn) => JoiningPerson.Of(signedIn).RequireAddress();

    /// <summary>
    /// Refuses, with <see cref="JoinRequestNotWaitingException"/>, a request that does not wait for an answer of this caller: the same refusal for one of
    /// a team space they do not administer as for one that never was.
    /// </summary>
    internal static void RequireAnswerable(JoinRequests requests, JoinRequestId id, IUserAuthorization caller)
    {
        if (!SpaceMembers.AreManagedBy(caller, requests.WaitingAs(id).Wish.Space))
        {
            throw new JoinRequestNotWaitingException();
        }
    }
}
