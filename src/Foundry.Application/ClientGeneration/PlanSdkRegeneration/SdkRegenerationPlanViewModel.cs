using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// What a regeneration writes in an SDK repository (EP-007): from which contract Foundry imported, with which Kiota, and its text
/// (<see cref="Contract"/>), none when the repository is already generated from it.
/// </summary>
public sealed record SdkRegenerationPlanViewModel(SdkContractViewModel Source, SdkToolchain Toolchain)
{
    /// <summary>The version of the Kiota the repository pins.</summary>
    public string GeneratorVersion => Toolchain.Generator.Value;

    /// <summary>The project of the repository.</summary>
    public SdkProject Project => SdkProject.Of(new SdkTarget(new ApiName(Source.Api), Toolchain.Language));

    public SdkContract? Contract { get; init; }

    /// <summary>The version and the changes it releases; none when nothing is generated.</summary>
    public SdkRelease? Release { get; init; }
}
