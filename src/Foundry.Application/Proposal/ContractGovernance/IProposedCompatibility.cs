namespace Foundry.Application.Proposal;

/// <summary>
/// Port of Proposal (E1.14): how a proposed contract text changes the one in force, classified by Contract governance.
/// The async twin is the one an async use case awaits; the synchronous member stays for the callers that are synchronous.
/// Its adapter, <c>GovernedCompatibility</c> in Infrastructure, calls the
/// published query of Contract governance and translates its answer into <see cref="ProposedCompatibility"/>.
/// </summary>
public interface IProposedCompatibility
{
    /// <summary>Unavailable when a text cannot be read or classified: never a refusal.</summary>
    ProposedCompatibility Classify(string current, string proposed);

    /// <summary>The async twin of <see cref="Classify"/>: the same classification, unavailable when a text cannot be read.</summary>
    ValueTask<ProposedCompatibility> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken);
}
