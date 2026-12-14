using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Proposal's own record: the contract text with the links added, and the links that could not be added (E3.7).</summary>
public sealed record ProposedContractLinks(string Revised, ValueList<ProposedContractLink> Refused)
{
    /// <summary>No link was asked for: the contract text as it is, nothing refused.</summary>
    internal static ProposedContractLinks Unasked(string contract) => new(contract, []);
}
