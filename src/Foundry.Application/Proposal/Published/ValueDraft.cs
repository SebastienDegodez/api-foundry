namespace Foundry.Application.Proposal.Published;

/// <summary>Published record: one value of a submitted item, its path, its JSON text and its origin (<c>contract</c>, <c>generators.format v1</c>).</summary>
public sealed record ValueDraft(string Path, string Value, string Origin);
