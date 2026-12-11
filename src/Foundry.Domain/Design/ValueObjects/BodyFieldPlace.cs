namespace Foundry.Domain.Design;

/// <summary>
/// A body field an operation declares, where a call may carry it (FR-103): the part of the call (<c>request</c> or a
/// status) and the path of the field in its body. A name, never a value.
/// </summary>
public sealed record BodyFieldPlace(string Part, FieldPath Path);
