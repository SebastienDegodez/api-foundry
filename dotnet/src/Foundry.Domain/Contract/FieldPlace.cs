namespace Foundry.Domain.Contract;

/// <summary>A field of a call: its part, <c>request</c> or the status that answered it (<c>201</c>), and its trail (E2.9).</summary>
public sealed record FieldPlace(string Part, FieldTrail Trail);
