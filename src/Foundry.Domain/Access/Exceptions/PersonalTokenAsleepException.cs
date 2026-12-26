namespace Foundry.Domain.Access;

/// <summary>Refusal: the person of the token has not signed in to Foundry for too long (A6.2); it serves again once they do.</summary>
public sealed class PersonalTokenAsleepException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PersonalTokenAsleep";
}
