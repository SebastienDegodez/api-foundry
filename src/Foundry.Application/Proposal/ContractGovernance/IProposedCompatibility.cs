namespace Foundry.Application.Proposal;

/// <summary>
/// Port of Proposal (E1.14): how a proposed contract text changes the one in force, classified by Contract governance.
/// Synchronous while the use cases that call it are. Its adapter, <c>GovernedCompatibility</c> in Infrastructure, calls the
/// published query of Contract governance and translates its answer into <see cref="ProposedCompatibility"/>.
/// </summary>
public interface IProposedCompatibility
{
    /// <summary>Unavailable when a text cannot be read or classified: never a refusal.</summary>
    ProposedCompatibility Classify(string current, string proposed);
}
