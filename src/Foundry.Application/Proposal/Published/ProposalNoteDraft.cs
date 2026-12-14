using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal.Published;

/// <summary>Published record: what the producer reports about the proposal as a whole, a reason (<c>UnusedDictionary</c>) and its parameters.</summary>
public sealed record ProposalNoteDraft(string Reason, ValueList<string> Parameters);
