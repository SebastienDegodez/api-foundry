namespace Foundry.Application.Catalogue;

/// <summary>What the mock answered to a request sent by <see cref="IMicrocksMocksGateway"/>: its status, its media type when it gives one, and its body as text.</summary>
public sealed record MockAnswer(int Status, string? MediaType, string Body);
