namespace Foundry.Api.Security;

/// <summary>Refusal of a request that names no team space while the caller belongs to none or to several.</summary>
internal sealed class TeamSpaceNotChosenException() : Exception(Reason)
{
    public const string Reason = "TeamSpaceNotChosen";
}
