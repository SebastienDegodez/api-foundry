using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Contract;

/// <summary>
/// One contract of a team space as its source holds it now (E1.9, E2.4): its text and, when it was read in the team's
/// repository, the branch it was read on. Its statics decide what the answers of the ports mean for a contract: a Microcks
/// contract is the one of its artifact name; a repository contract is the one of its path on the main branch. A source that
/// holds none of it answers none. Reads only.
/// </summary>
public sealed record LocatedContract(string Content, RepositoryBranch? Branch)
{
    /// <summary>The contract Microcks holds for the API, when it holds one under that artifact name.</summary>
    public static LocatedContract? Imported(Func<ContractText?> text, string artifact)
    {
        try
        {
            return text() is { } found && found.Artifact == artifact ? new LocatedContract(found.Content, null) : null;
        }
        catch (ContractNotSupportedException)
        {
            return null;
        }
    }

    /// <summary>The contract of the team's declared repository at that path, read on its main branch.</summary>
    public static LocatedContract? InRepository(AuditableContracts found, string artifact) =>
        found.Repository is { } repository
        && found.Contracts.FirstOrDefault(contract => contract.Source == TeamContract.Git && contract.Artifact == artifact) is { } contract
            ? new LocatedContract(contract.Content, new RepositoryBranch(repository, new BranchName(TeamContracts.Main)))
            : null;
}
