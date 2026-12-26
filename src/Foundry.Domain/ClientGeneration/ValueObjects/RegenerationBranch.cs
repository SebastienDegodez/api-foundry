namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The branch an SDK repository is regenerated on, its default one, and on Azure DevOps the identifier of the pipeline that does it (EP-007); no
/// pipeline on GitHub, nor when Foundry cannot read it: a run of Azure DevOps is then refused.
/// </summary>
public sealed record RegenerationBranch(string Name, string? Pipeline);
