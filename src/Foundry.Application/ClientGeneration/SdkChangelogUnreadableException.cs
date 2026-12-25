namespace Foundry.Application.ClientGeneration;

/// <summary>Refusal: the <c>CHANGELOG.md</c> of the SDK repository is neither UTF-8 nor marked as another Unicode encoding (EP-007), so that an entry could not be added without spoiling it. Nothing is written.</summary>
public sealed class SdkChangelogUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkChangelogUnreadable";
}
