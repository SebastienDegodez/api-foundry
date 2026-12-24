namespace Foundry.Domain.ClientGeneration;

/// <summary>The very text of a contract in git: its file, at a commit (EP-007).</summary>
public sealed record ContractOrigin(ContractSource Source, ContractCommit Commit)
{
    /// <summary>The repository and the commit, which name it out of Foundry; its path stays Foundry's.</summary>
    public ContractReference Reference => new(Source.Repository, Commit);
}
