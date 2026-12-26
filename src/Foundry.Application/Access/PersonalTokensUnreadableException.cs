namespace Foundry.Application.Access;

/// <summary>
/// Refusal: the personal tokens, what the instance allows them, or what was last read of their people, cannot be read (A6.3). No token is accepted meanwhile, whatever it
/// is: nobody can tell what it is limited to.
/// </summary>
public sealed class PersonalTokensUnreadableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PersonalTokensUnreadable";
}
