namespace Foundry.Application.Access;

/// <summary>Refusal: a personal token is created by the person themselves, signed in to the web page of Foundry; never with a token, by an agent, nor by an identity that does not say who it is and when it was read (A6.1).</summary>
public sealed class WebSignInRequiredException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "WebSignInRequired";
}
