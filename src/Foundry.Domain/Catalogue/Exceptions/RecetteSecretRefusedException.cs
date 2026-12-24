namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the text is no secret that can be sent to a recette and kept out of the outputs (NFR-04); it is never repeated.</summary>
public sealed class RecetteSecretRefusedException(RecetteSecretFlaw flaw) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message of the flaw.</summary>
    public const string Reason = "RecetteSecretRefused";

    public RecetteSecretFlaw Flaw { get; } = flaw;
}

/// <summary>What is wrong with a secret.</summary>
public enum RecetteSecretFlaw
{
    /// <summary>There is none.</summary>
    Missing,

    /// <summary>It holds a space or a character no header carries.</summary>
    NotSendable,

    /// <summary>It is under <see cref="RecetteSecret.Shortest"/> characters.</summary>
    TooShort,
}
