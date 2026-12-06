namespace Foundry.Api.Security;

/// <summary>Refusal of a request only an administrator of the instance may make (E4.5).</summary>
internal sealed class NotAnAdministratorException() : Exception(Reason)
{
    public const string Reason = "NotAnAdministrator";
}
