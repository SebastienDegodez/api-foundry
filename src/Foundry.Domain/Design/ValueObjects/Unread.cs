namespace Foundry.Domain.Design;

/// <summary>
/// What a consolidated document left out: the calls held out of it, and what its inference did not read or did not
/// write.
/// </summary>
public sealed record Unread(PendingCalls Pending, Omissions Omissions);
