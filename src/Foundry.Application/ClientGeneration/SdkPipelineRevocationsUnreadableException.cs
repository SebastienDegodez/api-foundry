namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: nobody can tell now whether the pipelines of the SDK repositories were revoked (EP-007): none reads a contract nor is started until it can be
/// told. Told under the reason of the trusted pipelines, since it is their storage an operator restores.
/// </summary>
public sealed class SdkPipelineRevocationsUnreadableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TrustedPipelinesUnreadable";
}
