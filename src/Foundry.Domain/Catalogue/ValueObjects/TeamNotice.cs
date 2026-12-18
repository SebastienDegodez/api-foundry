using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A notice and the team space it is for (FR-303).</summary>
public sealed record TeamNotice(TeamSpaceId Team, ConsumerNotice Notice);
