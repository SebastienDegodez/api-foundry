namespace Foundry.Application.Shared;

/// <summary>Refusal of a request only an administrator of the instance may make (E4.5), raised by <see cref="IUserAuthorization"/>.</summary>
public sealed class NotAnAdministratorException() : Exception(Reason)
{
    public const string Reason = "NotAnAdministrator";
}
