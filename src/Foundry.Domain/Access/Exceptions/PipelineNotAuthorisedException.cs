namespace Foundry.Domain.Access;

/// <summary>Refusal: the pipeline of this repository is not authorised for this API, or no more (EP-007).</summary>
public sealed class PipelineNotAuthorisedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PipelineNotAuthorised";
}
