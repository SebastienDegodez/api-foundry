namespace Foundry.Application.Shared;

/// <summary>
/// Refusal of a request only a person of the company itself may make (FR-603, NFR-07): an identity issued for a partner
/// company is never taken for a member of an internal team, whatever groups it carries; raised by <see cref="IUserAuthorization"/>.
/// </summary>
public sealed class NotAnInternalUserException() : Exception(Reason)
{
    public const string Reason = "NotAnInternalUser";
}
