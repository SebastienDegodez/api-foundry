using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Command: the operations of each API of the catalogue, read at a pass of the projection (FR-103).</summary>
public sealed record ProjectApiOperationsCommand(PassId PassId);
