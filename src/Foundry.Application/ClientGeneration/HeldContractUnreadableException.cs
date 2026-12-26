namespace Foundry.Application.ClientGeneration;

/// <summary>Refusal: the file is not an OpenAPI 3.x contract with a title and a version (FR-401); nothing is written.</summary>
public sealed class HeldContractUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "HeldContractUnreadable";
}
