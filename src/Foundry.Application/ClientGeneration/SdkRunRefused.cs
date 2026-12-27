using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// A run that may not read the contract of an SDK (EP-007), for the log of Foundry: what its token named, and what the forge says now of the repository
/// given; none when no repository is given for that API, when its pipeline is revoked, when no team owns the API or it is deleted from the catalogue, or when
/// Foundry cannot read it.
/// </summary>
public sealed record SdkRunRefused(PipelineRun Run, SdkRepositoryIdentity? Expected);
