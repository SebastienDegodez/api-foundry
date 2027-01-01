using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Command: one counting pass of the replica that runs it (FR-102, FR-103, NFR-02), every ten minutes and once more when
/// it stops cleanly; <paramref name="Replica"/> names that replica and its start; <paramref name="Last"/>
/// says that no pass of this replica follows, its traffic being forgotten with it.
/// </summary>
public sealed record CountObservedTrafficCommand(string Replica, PassId PassId, bool Last = false);
