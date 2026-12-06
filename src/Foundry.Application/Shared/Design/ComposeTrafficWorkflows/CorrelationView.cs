namespace Foundry.Application.Shared.Design;

/// <summary>
/// Published language: how the calls of a journey are correlated (§14 H9): the business header the team chose
/// (<c>x-correlation-id</c> when blank) and whether the <c>trace_id</c> stands in when a call carries none.
/// </summary>
public sealed record CorrelationView(string Header, bool TraceFallback);
