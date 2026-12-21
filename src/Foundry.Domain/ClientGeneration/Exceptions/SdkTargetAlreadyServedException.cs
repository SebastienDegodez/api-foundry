using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: the API already has an SDK repository in that language, another one; it keeps the one given first (EP-007).
/// </summary>
public sealed class SdkTargetAlreadyServedException(SdkTarget target, RepositoryName repository) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkTargetAlreadyServed";

    public SdkTarget Target { get; } = target;

    /// <summary>The repository the API already has in that language.</summary>
    public RepositoryName Repository { get; } = repository;
}
