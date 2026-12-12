using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The version in force and the version proposed, compared with it (FR-301): « v2.4.1 → v3.0.0 ».</summary>
public sealed record ComparedVersions(ApiVersion Current, ApiVersion Proposed);
