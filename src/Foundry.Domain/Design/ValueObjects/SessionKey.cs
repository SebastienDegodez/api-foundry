namespace Foundry.Domain.Design;

/// <summary>
/// The session a call belongs to: what correlates it and the value it shares with the other calls of its session. A
/// header value and a trace id are never the same session.
/// </summary>
internal sealed record SessionKey(CorrelationSource Source, string Value);
