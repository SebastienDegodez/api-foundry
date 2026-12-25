using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// What a regeneration writes in an SDK repository (EP-007): from which contract Foundry imported, with which Kiota, and its text
/// (<see cref="Contract"/>), none when the repository is already generated from it.
/// </summary>
public sealed record SdkRegenerationPlanViewModel(SdkContractViewModel Source, string GeneratorVersion)
{
    public SdkContract? Contract { get; init; }

    /// <summary>The version and the changes it releases; none when nothing is generated.</summary>
    public SdkRelease? Release { get; init; }
}
