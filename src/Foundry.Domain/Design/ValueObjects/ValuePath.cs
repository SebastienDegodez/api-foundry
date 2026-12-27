namespace Foundry.Domain.Design;

/// <summary>
/// Where a value sits in an example: <c>request.parameters.name</c>, <c>request.headers.Idempotency-Key</c>,
/// <c>request.body.customer.email</c>, <c>response.body[0].price</c>.
/// </summary>
public sealed record ValuePath(string Text)
{
    private const string ParametersPrefix = "request.parameters.";
    private const string HeadersPrefix = "request.headers.";
    private const string ResponseBodyPrefix = "response.body.";

    internal static ValuePath Parameter(string name) => new(ParametersPrefix + name);

    internal static ValuePath Header(string name) => new(HeadersPrefix + name);

    internal static ValuePath RequestBody() => new("request.body");

    internal static ValuePath ResponseBody() => new("response.body");

    internal ValuePath Property(string name) => new(Text + "." + name);

    /// <summary>Whether it is <paramref name="other"/> or a path within it.</summary>
    internal bool IsWithin(ValuePath other) =>
        Text == other.Text
        || Text.StartsWith(other.Text + ".", StringComparison.Ordinal)
        || Text.StartsWith(other.Text + "[", StringComparison.Ordinal);

    /// <summary>The name of the request parameter it is the place of; none for another place.</summary>
    internal string? ParameterName() => Text.StartsWith(ParametersPrefix, StringComparison.Ordinal) ? Text[ParametersPrefix.Length..] : null;

    /// <summary>
    /// The request paths whose value a response field reuses, first found first (E1.8): the request body field at the same
    /// path, then, for a property of the response body itself, the request parameter of that name; none outside the
    /// response body's properties.
    /// </summary>
    internal IReadOnlyList<ValuePath> RequestCounterparts()
    {
        if (!Text.StartsWith(ResponseBodyPrefix, StringComparison.Ordinal))
        {
            return [];
        }

        var member = Text[ResponseBodyPrefix.Length..];
        var body = RequestBody().Property(member);
        return member.Contains('.', StringComparison.Ordinal) || member.Contains('[', StringComparison.Ordinal)
            ? [body]
            : [body, Parameter(member)];
    }

    internal ValuePath Element(int index) => new(Text + "[" + index + "]");
}
