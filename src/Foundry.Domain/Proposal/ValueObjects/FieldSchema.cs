using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>Whether a field is required, and the types it was seen with (<c>string</c>), never its values (NFR-02).</summary>
public sealed record FieldSchema(bool Required, ValueList<string> Types);
