namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a person gives as their access secret to the recette of an API, as they wrote it, none when they gave none (FR-502): it
/// becomes a <see cref="RecetteSecret"/> only once the call needs one, so that a call refused for another reason first never asks
/// for it. Its text is never told, not even by <see cref="ToString"/>.
/// </summary>
public sealed class OfferedSecret(string? written)
{
    /// <summary>The secret; refused with <see cref="RecetteSecretRefusedException"/> when there is none, or none that can be sent.</summary>
    public RecetteSecret Usable() => RecetteSecret.Of(written);

    /// <summary>Never what was written.</summary>
    public override string ToString() => RecetteSecret.Mark;
}
