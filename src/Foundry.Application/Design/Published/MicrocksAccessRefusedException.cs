namespace Foundry.Application.Design.Published;

/// <summary>
/// Refusal: Microcks, or the identity provider asked for the token to read it with, does not let the person who asks read it
/// (PRD-access A1.5). Never <see cref="MicrocksUnavailableException"/>, which a listing tolerates: Foundry does not read
/// with its own account what the person may not.
/// </summary>
public sealed class MicrocksAccessRefusedException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "MicrocksAccessRefused";

    public MicrocksAccessRefusedException()
        : base(Reason)
    {
    }
}
