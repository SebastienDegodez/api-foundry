using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>The regeneration a pull request open in an SDK repository proposes (EP-007): the version of the contract its code is generated from, and its address.</summary>
public sealed record SdkRegenerationOpen(ApiVersion Contract, Uri PullRequest);
