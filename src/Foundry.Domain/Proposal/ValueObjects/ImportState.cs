using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// Where a delivered example stands in Microcks (FR-104): its <see cref="MicrocksImport"/>, and the later version of its API
/// that does not hold it yet when there is one (Q1 of EP-001-S12).
/// </summary>
public sealed record ImportState(MicrocksImport Kind, ApiVersion? LaterVersion);
