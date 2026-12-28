using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>Port (EP-007): what the SDK repository the command line runs in tells of its next release: its version, and what its contract becomes.</summary>
public interface ISdkReleasesGateway
{
    /// <summary>The version of the main branch, and the one the team chose on the pull request still open, for the contract at this commit or for a former one.</summary>
    Task<SdkVersions> VersionsAsync(SdkProject project, string commit, CancellationToken cancellationToken);

    /// <summary>
    /// The changes from the contract the repository holds to this one, classified as the portal classifies them, each with whether
    /// its guide is among these; <see cref="SdkChanges.Unclassified"/> when either contract cannot be compared.
    /// </summary>
    Task<SdkChanges> ChangesToAsync(SdkProject project, SdkContract next, IReadOnlyList<SdkGuidedChangeViewModel> guides, CancellationToken cancellationToken);
}
