using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Command: the calls of the old and the new version of each API by calling service, counted at a pass of the projection (FR-305, FR-303).</summary>
public sealed record ProjectVersionCallsCommand(PassId PassId);
