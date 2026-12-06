namespace Foundry.Domain.Traffic;

/// <summary>The method of an observed request: <c>GET</c>, <c>POST</c>…</summary>
public sealed record HttpMethod(string Value);
