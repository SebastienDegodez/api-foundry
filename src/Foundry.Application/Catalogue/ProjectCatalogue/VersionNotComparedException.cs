using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>A pass of the catalogue could not compare a version this pull request proposes: the comparisons kept of it before stay.</summary>
public sealed class VersionNotComparedException(PullRequestKey proposal, Exception reason)
    : Exception($"A version proposed by the pull request {proposal.Number.Value} of {proposal.Repository.Value} could not be compared", reason);
