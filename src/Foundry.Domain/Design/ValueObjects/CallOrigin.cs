namespace Foundry.Domain.Design;

/// <summary>
/// Where a call comes from, as its span told it (E2.9, FR-303): the trace id of its span, none for a HAR call, and the
/// service that called it, none when nobody was named.
/// </summary>
public sealed record CallOrigin(string? Trace, CallerName? Caller);
