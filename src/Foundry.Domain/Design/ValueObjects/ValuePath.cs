namespace Foundry.Domain.Design;

/// <summary>
/// Where a value sits in an example: <c>request.parameters.name</c>, <c>request.headers.Idempotency-Key</c>,
/// <c>request.body.customer.email</c>, <c>response.body[0].price</c>; in a message, <c>eventMessage.headers.trace</c> and
/// <c>eventMessage.payload.customer.email</c>; in a call of GraphQL, <c>request.body.variables.id</c> and <c>response.body.data.film.title</c>.
/// </summary>
public sealed record ValuePath(string Text)
{
    private const string ParametersPrefix = "request.parameters.";
    private const string HeadersPrefix = "request.headers.";
    private const string RequestBodyPlace = "request.body";
    private const string MessageHeadersPrefix = "eventMessage.headers.";
    private const string MessageContent = "eventMessage.payload";
    private const string ResponseBodyPlace = "response.body";
    private const string ResponseBodyPrefix = ResponseBodyPlace + ".";
    private const string ResponseStatusPlace = "response.status";
    private const string Variables = "request.body.variables";

    internal static ValuePath Parameter(string name) => new(ParametersPrefix + name);

    internal static ValuePath Header(string name) => new(HeadersPrefix + name);

    internal static ValuePath RequestBody() => new(RequestBodyPlace);

    internal static ValuePath ResponseBody() => new(ResponseBodyPlace);

    internal static ValuePath ResponseStatus() => new(ResponseStatusPlace);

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

    /// <summary>The same place in the message a request stands for: its headers and its content, which are all a message has.</summary>
    internal ValuePath InMessage() =>
        Text.StartsWith(HeadersPrefix, StringComparison.Ordinal)
            ? new ValuePath(MessageHeadersPrefix + Text[HeadersPrefix.Length..])
            : new ValuePath(MessageContent + Text[RequestBodyPlace.Length..]);

    /// <summary>The same place in the call of GraphQL a request and its response stand for: an argument among the variables, a field of the answer under <c>data</c>.</summary>
    internal ValuePath InGraphQl(GraphQlQuery query)
    {
        if (Text.StartsWith(RequestBodyPlace, StringComparison.Ordinal))
        {
            return new ValuePath(Variables + Text[RequestBodyPlace.Length..]);
        }

        if (!IsWithin(ResponseBody()))
        {
            return this;
        }

        return new ValuePath(ResponseBodyPlace + query.DataPlace() + Text[ResponseBodyPlace.Length..]);
    }

    internal ValuePath Element(int index) => new(Text + "[" + index + "]");
}
