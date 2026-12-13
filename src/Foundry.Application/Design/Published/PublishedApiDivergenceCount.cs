using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Read model of <see cref="IDesignApiDivergenceCounts"/> (FR-102, NFR-02, EP-001-S10): for one API counted, its distinct
/// divergences breaking and non-breaking, how many of them a decision of the team space that counted them accepted (its
/// rule ignored for the API, E2.6), and the start of its last hour of counts. Numbers and a date only, never a value.
/// </summary>
public sealed record PublishedApiDivergenceCount(ApiIdentity Api, int Breaking, int NonBreaking, int Accepted, DateTimeOffset LastHour);
