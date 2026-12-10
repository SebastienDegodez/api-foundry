namespace Foundry.Domain.Proposal;

/// <summary>A JSON type a field was seen with (<c>string</c>, <c>integer</c>), never one of its values (NFR-02).</summary>
public sealed record FieldType(string Name);
