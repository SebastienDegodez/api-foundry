namespace Foundry.Domain.Catalogue;

/// <summary>The number a field has in its message, by which it is sent, and what it holds.</summary>
public sealed record GrpcSlot(int Number, GrpcShape Shape);
