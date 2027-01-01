using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Command: one counting pass of the replica that runs it (FR-102, FR-103, NFR-02), every ten minutes and once more when
/// it stops cleanly; <paramref name="Replica"/> names that replica and its start.
/// </summary>
public sealed record CountObservedTrafficCommand(string Replica, PassId PassId);
