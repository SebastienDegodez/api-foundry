using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The contracts of a team space (<c>ListTeamContracts</c>) read as REST contracts, those of its bound repository first; a
/// contract Foundry cannot read is left out. A pure static: the read function is passed in. Reads only.
/// </summary>
internal static class TeamRestContracts
{
    /// <summary>The contracts read, git first, and the sources that did not answer.</summary>
    internal static Read Of(TeamContracts contracts, Func<ContractDocument, RestContract> read) =>
        new(
            [.. contracts.Contracts.OrderBy(contract => ApiTrafficCandidates.Git != contract.Source).Select(contract => Readable(contract, read)).OfType<ReadContract>()],
            [.. contracts.Unreached]);

    private static ReadContract? Readable(TeamContract contract, Func<ContractDocument, RestContract> read)
    {
        var document = new ContractDocument(contract.Artifact, contract.Content);
        try
        {
            return new ReadContract(contract.Source, contract.Owner, document, read(document));
        }
        catch (Exception unreadable) when (unreadable is not OutOfMemoryException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    /// <summary>The contracts read and the sources that did not answer.</summary>
    internal sealed record Read(ValueList<ReadContract> Contracts, ValueList<string> Unreached)
    {
        internal IReadOnlyList<RestContract> RestContracts() => [.. Contracts.Select(contract => contract.Contract)];
    }

    /// <summary>One contract read: its source, owner, document and REST contract.</summary>
    internal sealed record ReadContract(string Source, ApiOwner Owner, ContractDocument Document, RestContract Contract);
}
