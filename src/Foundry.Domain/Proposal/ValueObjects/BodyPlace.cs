namespace Foundry.Domain.Proposal;

/// <summary>The body a field of a proposed contract is in: <c>request</c>, or <c>response</c> and its status (<c>response 202</c>).</summary>
public sealed record BodyPlace(string Value);
