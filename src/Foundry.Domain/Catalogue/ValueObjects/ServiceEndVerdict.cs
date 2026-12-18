namespace Foundry.Domain.Catalogue;

/// <summary>What the journal of the calendar decides about a date announced (FR-305, Q2).</summary>
public enum ServiceEndVerdict
{
    /// <summary>The date is fixed, or moved: recorded.</summary>
    Announced,

    /// <summary>The date already in force: nothing to record.</summary>
    Unchanged,

    /// <summary>A date before the day it is announced: refused.</summary>
    InThePast,

    /// <summary>The date in force is already passed: it is not moved any more.</summary>
    Passed,
}
