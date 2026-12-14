using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The links deduced from traffic for a contract, in deduction order, and what becomes of the contract when some are
/// refused (E3.7): the original contract stays as it is when no link is added.
/// </summary>
public sealed record LinkCandidates(ValueList<LinkCandidate> Links)
{
    /// <summary>Whether each link is refused, in deduction order.</summary>
    public IEnumerable<bool> Refusals()
    {
        return Links.Select(link => link.IsRefused());
    }

    /// <summary>Whether no link is added: none was deduced, or every one is refused.</summary>
    public bool AddsNothing()
    {
        return Refusals().All(refused => refused);
    }

    /// <summary>The contract text once the links are added: the original when no link is added, else the proposed one.</summary>
    public string Revised(string original, string proposed)
    {
        return AddsNothing() ? original : proposed;
    }
}
