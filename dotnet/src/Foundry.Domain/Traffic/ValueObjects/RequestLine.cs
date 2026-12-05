namespace Foundry.Domain.Traffic;

/// <summary>The method and the target of an observed request.</summary>
public sealed record RequestLine(HttpMethod Method, RequestTarget Target);
