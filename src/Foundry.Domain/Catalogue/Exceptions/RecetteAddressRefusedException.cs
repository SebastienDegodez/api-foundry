namespace Foundry.Domain.Catalogue;

/// <summary>
/// Refusal: the text is no address a secret may be sent to (FR-502): <see cref="RecetteAddress"/> says which are. It never
/// repeats the text, which may hold a password.
/// </summary>
public sealed class RecetteAddressRefusedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RecetteAddressRefused";
}
