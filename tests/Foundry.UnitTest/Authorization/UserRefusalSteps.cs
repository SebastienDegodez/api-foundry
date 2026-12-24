// Shared bindings of the refusals of the user's rights (src/AGENTS.md section 11): a When step of any feature records in
// UserRefusal what its use case refused; these Then steps check it.
using Foundry.Application.Shared;
using Reqnroll;

namespace Foundry.UnitTest.Authorization;

/// <summary>What the use case of the last When step refused, shared by the bindings of the scenario.</summary>
public sealed class UserRefusal
{
    public Exception? Refused { get; set; }
}

[Binding]
public sealed class UserRefusalSteps(UserRefusal refusal)
{
    [Then(@"il est refusé car il n'administre pas l'instance")]
    public void TheUserIsRefusedAsNoAdministrator() => Assert.IsType<NotAnAdministratorException>(refusal.Refused);

    [Then(@"^il est refusé car il n'est pas membre de ([a-z-]+)$")]
    public void TheUserIsRefusedAsNoMemberOf(string space) =>
        Assert.Equal(space, Assert.IsType<NotATeamSpaceMemberException>(refusal.Refused).TeamSpace);

    [Then(@"^il est refusé car il lui manque « Trafic : Modifier » dans ([a-z-]+)$")]
    public void TheUserMayNotChangeTheTraffic(string space) =>
        Assert.Equal(space, Assert.IsType<TrafficChangeMissingException>(refusal.Refused).TeamSpace);

    [Then(@"^il est refusé car il lui manque « API : Modifier » dans ([a-z-]+)$")]
    public void TheUserMayNotChangeTheTeamSpace(string space) =>
        Assert.Equal(space, Assert.IsType<ReaderMayNotChangeException>(refusal.Refused).TeamSpace);
}
