namespace Foundry.Application.Proposal.Published;

/// <summary>Published record: what the producer reports about one value of a submitted item, its path and a reason (<c>NoRequiredField</c>).</summary>
public sealed record NoteDraft(string Path, string Reason);
