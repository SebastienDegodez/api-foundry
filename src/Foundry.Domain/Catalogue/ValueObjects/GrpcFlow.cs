namespace Foundry.Domain.Catalogue;

/// <summary>What goes one way in a call: the full name of its message, and whether any number of them follow one another (<c>stream</c>).</summary>
public sealed record GrpcFlow(string Type, bool Streamed);
