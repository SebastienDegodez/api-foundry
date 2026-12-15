using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Command: the delivered examples of each API of the catalogue, read at a pass of the projection (FR-102, FR-104).</summary>
public sealed record ProjectApiExamplesCommand(PassId PassId);
