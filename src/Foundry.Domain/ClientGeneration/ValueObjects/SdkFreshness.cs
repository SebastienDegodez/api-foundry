using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Whether the code of an SDK is the one of the contract in force (PRD of the portal P4.10, EP-007), so that a consumer knows
/// whether they can use it: up to date; else its regeneration, in review while its pull request is open, expected before.
/// </summary>
public abstract record SdkFreshness
{
    private protected SdkFreshness()
    {
    }

    /// <summary>The code is generated from the contract in force.</summary>
    public static SdkFreshness UpToDate { get; } = new SdkUpToDate();
}

/// <summary>The code is generated from the contract in force.</summary>
public sealed record SdkUpToDate : SdkFreshness;

/// <summary>The code is late, and a pull request proposes this regeneration.</summary>
public sealed record SdkRegenerationInReview(SdkRegenerationOpen Regeneration) : SdkFreshness;

/// <summary>The code is late, and no pull request proposes the version in force yet.</summary>
public sealed record SdkRegenerationExpected(ApiVersion InForce) : SdkFreshness;
