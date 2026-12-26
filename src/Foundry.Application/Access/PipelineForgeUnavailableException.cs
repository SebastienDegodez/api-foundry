namespace Foundry.Application.Access;

/// <summary>Refusal: the forge of a repository does not answer (EP-007): whether its pipeline is to be trusted is not known.</summary>
public sealed class PipelineForgeUnavailableException(Exception? cause = null) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PipelineForgeUnavailable";
}
