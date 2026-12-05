namespace Foundry.Domain.Design;

/// <summary>
/// What correlates a session (§14 H9): the business header, or the trace id alone, which covers one call and its
/// sub-calls, never a whole journey.
/// </summary>
public enum CorrelationSource
{
    Header,
    Trace,
}
