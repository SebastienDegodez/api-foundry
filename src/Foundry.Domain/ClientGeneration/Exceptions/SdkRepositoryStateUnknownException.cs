using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: the forge of the SDK repository tells nothing of it (it does not answer, or Foundry's application cannot read
/// the repository), so Foundry does not know whether its initialisation is open or merged, and opens none (EP-007).
/// </summary>
public sealed class SdkRepositoryStateUnknownException(RepositoryName repository) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkRepositoryStateUnknown";

    public RepositoryName Repository { get; } = repository;
}
