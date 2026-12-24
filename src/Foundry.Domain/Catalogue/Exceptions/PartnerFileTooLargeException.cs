namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: a file to import is larger than any an exported partner company takes (FR-603); it is not read.</summary>
public sealed class PartnerFileTooLargeException(int kibibytes) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerFileTooLarge";

    /// <summary>The largest size read, in KiB.</summary>
    public int Kibibytes { get; } = kibibytes;
}
