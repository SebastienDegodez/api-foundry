using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Who answers a request to join a team space (A2.11): who manages its members (<see cref="SpaceMembers.AreManagedBy"/>). Takes its port as an argument.</summary>
internal static class JoinAnswers
{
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
