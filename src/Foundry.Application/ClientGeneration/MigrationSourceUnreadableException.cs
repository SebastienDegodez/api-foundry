namespace Foundry.Application.ClientGeneration;

/// <summary>Refusal: what answers at the address of the Foundry instance is not its portal (FR-505), as the sign-in page of a proxy: no change is told absent from such an answer.</summary>
public sealed class MigrationSourceUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "MigrationSourceUnreadable";
}
