using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Read model of <see cref="IDesignApiDivergenceCounts"/> (FR-102, NFR-02, EP-001-S10): for one API counted, its distinct
/// divergences breaking and non-breaking, how many of them a decision of the team space that counted them accepted (its
/// rule ignored for the API, E2.6), and the start of its last hour of counts. Numbers and a date only, never a value.
/// </summary>
public sealed record PublishedApiDivergenceCount(ApiIdentity Api, int Breaking, int NonBreaking, int Accepted, DateTimeOffset LastHour)
{
    /// <summary>The same divergences, operation by operation: one count per operation with a divergence, in no order (EP-001-S24).</summary>
    public IReadOnlyList<PublishedOperationDivergenceCount> Operations { get; init; } = [];

    /// <summary>Whether every count and every decision of the team spaces could be read: when not, these numbers may miss some.</summary>
    public bool ReadWhole { get; init; } = true;

    /// <summary>
    /// Its distinct divergences no decision accepted, each with the start of the first hour of the window that counted it
    /// (EP-001-S21): names only, never a value.
    /// </summary>
    public IReadOnlyList<PublishedSeenDivergence> Unaccepted { get; init; } = [];
}

/// <summary>
/// A divergence of an API no decision accepted (EP-001-S21): its operation, the rule that found it, the part of the call
/// (<c>request</c> or a status) and the field (empty for a status), and the start of the first hour of the window that
/// counted it.
/// </summary>
public sealed record PublishedSeenDivergence(OperationKey Operation, string Rule, string Part, string Field, DateTimeOffset SeenAt);

/// <summary>The distinct divergences of one operation of an API (EP-001-S24): its key, breaking, non-breaking, and how many of them were accepted.</summary>
public sealed record PublishedOperationDivergenceCount(OperationKey Operation, int Breaking, int NonBreaking, int Accepted);
