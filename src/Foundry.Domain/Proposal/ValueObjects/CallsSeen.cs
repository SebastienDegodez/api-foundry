namespace Foundry.Domain.Proposal;

/// <summary>How many calls of an operation the traffic showed (<c>230</c>): a count, never what they carried (NFR-02).</summary>
public sealed record CallsSeen(int Count);
