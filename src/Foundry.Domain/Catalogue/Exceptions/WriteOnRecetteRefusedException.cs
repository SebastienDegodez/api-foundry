namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the operation writes, and the person did not allow a write outside the mock (FR-506); nothing is sent.</summary>
public sealed class WriteOnRecetteRefusedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message, which names the option that allows it.</summary>
    public const string Reason = "WriteOnRecetteRefused";
}
