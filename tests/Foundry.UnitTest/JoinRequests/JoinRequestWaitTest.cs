using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.JoinRequests;

/// <summary>How long a person who asked too often to join waits: until the oldest of the ten last requests is a day old.</summary>
public sealed class JoinRequestWaitTest
{
    private static readonly DateTimeOffset Now = new(2027, 1, 12, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_wait_ends_once_the_tenth_last_request_is_a_day_old()
    {
        var asked = Enumerable.Range(1, 11).Select(hours => EntryOf(JoinStep.Asking, Now.AddHours(-hours)));
        var held = Domain.Access.JoinRequests.Of([.. asked.Reverse(), EntryOf(JoinStep.Withdrawal, Now)], InstanceRoles.Undecided);

        var refused = Assert.Throws<TooManyJoinRequestsException>(() => held.Ask(RequestOf(), new RoleTrace("claire", Now)));

        Assert.Equal(14 * 3600, refused.RetryAfterSeconds);
    }

    private static JoinEntry EntryOf(JoinStep step, DateTimeOffset at) => new(new JoinChange(step, RequestOf()), new JoinMoment(new RoleTrace("claire", at), new RolesGiven(0)));

    private static JoinRequest RequestOf() => new(new JoinRequestId(Guid.NewGuid()), new JoinWish(new TeamSpaceId("checkout"), PersonEmail.Named("claire@acme.example")!));
}
