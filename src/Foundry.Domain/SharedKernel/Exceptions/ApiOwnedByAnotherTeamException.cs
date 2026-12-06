namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Refusal of a change to an API that belongs to another team (API ownership rule, §11 Isolation): correcting its
/// contract, proposing its examples or opening its pull request is its owner's. Names the API and its owner so that
/// the person knows whom to ask.
/// </summary>
public sealed class ApiOwnedByAnotherTeamException(ApiIdentity api, ApiOwner owner) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiOwnedByAnotherTeam";

    public ApiIdentity Api { get; } = api;

    public ApiOwner Owner { get; } = owner;
}
