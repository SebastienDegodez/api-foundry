namespace Foundry.Application.Shared;

/// <summary>Refusal of a request for a team space the user does not belong to, raised by <see cref="IUserAuthorization"/>.</summary>
public sealed class NotATeamSpaceMemberException(string teamSpace) : Exception(Reason)
{
    public const string Reason = "NotATeamSpaceMember";

    public string TeamSpace { get; } = teamSpace;
}
