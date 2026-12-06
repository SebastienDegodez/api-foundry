namespace Foundry.Api.Security;

/// <summary>Refusal of a request for a team space the caller does not belong to.</summary>
internal sealed class NotATeamSpaceMemberException(string teamSpace) : Exception(Reason)
{
    public const string Reason = "NotATeamSpaceMember";

    public string TeamSpace { get; } = teamSpace;
}
