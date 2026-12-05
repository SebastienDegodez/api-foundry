namespace Foundry.Domain.Design;

/// <summary>Where a scalar field sits in an operation's request: among its parameters or in its body, at that path.</summary>
public sealed record FieldPosition(FieldLocation Location, FieldPath Path)
{
    internal bool IsInBody() => Location == FieldLocation.Body;

    /// <summary>Where the field sits in an example's request.</summary>
    internal ValuePath ValuePath() => IsInBody() ? Path.InRequestBody() : Design.ValuePath.Parameter(Path.Text());
}
