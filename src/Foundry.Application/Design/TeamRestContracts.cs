using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The contracts of a team space (<c>ListTeamContracts</c>) read as REST contracts, those of its bound repository first; a
/// contract Foundry cannot read is left out. A pure static: the read function is passed in. Reads only.
/// </summary>
internal static class TeamRestContracts
{
    /// <summary>The contracts read, git first, each through <paramref name="read"/>, which takes the token last, and the sources that did not answer.</summary>
    internal static async ValueTask<Read> OfAsync(
        TeamContracts contracts, Func<ContractDocument, CancellationToken, ValueTask<RestContract>> read, CancellationToken cancellationToken)
    {
        var readable = new List<ReadContract>();
        foreach (var contract in contracts.Contracts.OrderBy(contract => ApiTrafficCandidates.Git != contract.Source))
        {
            if (await ReadableAsync(contract, contracts.Assigned, read, cancellationToken) is { } readContract)
            {
                readable.Add(readContract);
            }
        }
        return new Read([.. readable], [.. contracts.Unreached]);
    }

    private static async ValueTask<ReadContract?> ReadableAsync(
        TeamContract contract, AssignedApis assigned, Func<ContractDocument, CancellationToken, ValueTask<RestContract>> read, CancellationToken cancellationToken)
    {
        var document = new ContractDocument(contract.Artifact, contract.Content);
        try
        {
            var readable = await read(document, cancellationToken);
            return new ReadContract(contract.Source, assigned.OwnerOf(readable.Api.Name, contract.Owner), document, readable);
        }
        // Stryker disable once Logical : the pass-through of a host stop or an exhausted memory, which no test provokes
        catch (Exception unreadable) when (unreadable is not OutOfMemoryException and not OperationCanceledException)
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
