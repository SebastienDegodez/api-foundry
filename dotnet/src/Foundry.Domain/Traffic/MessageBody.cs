namespace Foundry.Domain.Traffic;

/// <summary>The body of a request or a response, as the sender recorded it (E2.2).</summary>
public sealed record MessageBody(string Content);
