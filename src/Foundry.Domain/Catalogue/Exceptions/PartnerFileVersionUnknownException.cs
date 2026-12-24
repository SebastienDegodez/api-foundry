namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the file of an exported partner company is of a version this Foundry does not read (FR-603).</summary>
public sealed class PartnerFileVersionUnknownException(long version) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerFileVersionUnknown";

    /// <summary>The version the file says.</summary>
    public long Version { get; } = version;
}
