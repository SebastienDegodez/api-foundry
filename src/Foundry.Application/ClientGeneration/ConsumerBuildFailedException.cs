namespace Foundry.Application.ClientGeneration;

/// <summary>Refusal: the consumer's project does not restore or build, for another reason than its code (FR-505): nothing is known of its lines, which is never told as « nothing touched ».</summary>
public sealed class ConsumerBuildFailedException(string output) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ConsumerBuildFailed";

    /// <summary>What the build wrote, untrusted: the consumer's project chooses it.</summary>
    public string Output { get; } = output;
}
