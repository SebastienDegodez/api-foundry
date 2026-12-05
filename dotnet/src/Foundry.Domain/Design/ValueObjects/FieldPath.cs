using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Where a field sits in a request: a parameter's name, or the names of the body properties from its root down to it,
/// written <c>customer.email</c>; empty for the body itself.
/// </summary>
public sealed record FieldPath(ValueList<string> Names)
{
    public static FieldPath Root() => new([]);

    internal static FieldPath Of(string name) => new([name]);

    internal FieldPath Child(string name) => new([.. Names, name]);

    internal bool IsRoot() => Names.Count == 0;

    /// <summary>The name of the field itself: <c>email</c> in <c>customer.email</c>.</summary>
    internal string Last() => Names[^1];

    internal string Head() => Names[0];

    internal FieldPath Tail() => new([.. Names.Skip(1)]);

    /// <summary>Where the field sits in an example's request body.</summary>
    internal ValuePath InRequestBody() => Under(ValuePath.RequestBody());

    /// <summary>Where the field sits in an example's response body.</summary>
    internal ValuePath InResponseBody() => Under(ValuePath.ResponseBody());

    private ValuePath Under(ValuePath body) => Names.Aggregate(body, (path, name) => path.Property(name));

    /// <summary>The path written with <c>.</c> between names.</summary>
    public string Text() => string.Join('.', Names);
}
