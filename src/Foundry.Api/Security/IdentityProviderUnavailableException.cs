namespace Foundry.Api.Security;

/// <summary>
/// The identity provider does not answer for now (no answer in time, a server error, too many requests): it neither confirms
/// nor refuses the session it is asked about. The request answers <c>IdentityProviderUnavailable</c> (503), asked again a few
/// seconds later; the session stays.
/// </summary>
internal sealed class IdentityProviderUnavailableException(Exception? failure = null) : Exception(Reason, failure)
{
    public const string Reason = "IdentityProviderUnavailable";
}
