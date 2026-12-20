using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: the last replay test the team's CI launched in Microcks against the mock of each version replayed, read at a
/// pass of the projection and kept on its replay, counts only (FR-302, NFR-02).
/// </summary>
public sealed record ProjectReplayTestsCommand(PassId PassId);
