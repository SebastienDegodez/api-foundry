using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: at a pass of the projection, the notices to the teams whose services call an operation a proposed version
/// breaks, before its merge (FR-303).
/// </summary>
public sealed record NotifyConsumerTeamsCommand(PassId PassId);
