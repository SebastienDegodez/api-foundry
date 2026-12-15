using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What an example's request changes from a reference request, as conditions a dispatch rule can test (#626): each
/// parameter, header and scalar of the body it sends with another value (<see cref="OneOfCondition"/>), each one it no
/// longer sends (<see cref="MissingCondition"/>), the members of an object body walked one by one. None when it changes
/// a value no condition tests (an array), so that its example is left unrouted. <c>Accept</c>, in any case, is never a
/// difference (#625): it negotiates the media type the example answers in, it never picks which example answers, so an
/// error example asking for <c>application/problem+json</c> is reached by its request whatever it accepts.
/// </summary>
internal static class RequestDifferences
{
    private const string Accept = "Accept";

    internal static ValueList<IDispatchCondition>? Between(ExampleRequest reference, ExampleRequest example, IReadOnlySet<string> pathParameters)
    {
        var parameters = reference.Parameters.Names().Union(example.Parameters.Names())
            .SelectMany(name => Difference(Place(name, pathParameters), ReplayedRequest.Text(reference.Parameters.Value(name)), ReplayedRequest.Text(example.Parameters.Value(name))));
        var headers = reference.Parameters.HeaderNames().Union(example.Parameters.HeaderNames(), StringComparer.OrdinalIgnoreCase)
            .Where(name => !string.Equals(name, Accept, StringComparison.OrdinalIgnoreCase))
            .SelectMany(name => Difference(new HeaderValue(name), reference.Parameters.Header(name), example.Parameters.Header(name)));
        var differences = parameters.Concat(headers).Concat(Body(string.Empty, reference.Body, example.Body)).ToList();
        return differences.Contains(null) ? null : [.. differences.OfType<IDispatchCondition>()];
    }

    private static IDispatchValue Place(string name, IReadOnlySet<string> pathParameters) =>
        pathParameters.Contains(name) ? new PathValue(name) : new QueryValue(name);

    private static IEnumerable<IDispatchCondition?> Difference(IDispatchValue value, string? reference, string? example) =>
        reference == example ? [] : [Condition(value, example)];

    private static IDispatchCondition Condition(IDispatchValue value, string? text) =>
        text is null ? new MissingCondition(value) : new OneOfCondition(value, new KnownValues([text]));

    private static IEnumerable<IDispatchCondition?> Body(string pointer, ExampleValue? reference, ExampleValue? example) =>
        reference?.Json == example?.Json ? [] : Changed(pointer, reference, example);

    private static IEnumerable<IDispatchCondition?> Changed(string pointer, ExampleValue? reference, ExampleValue? example)
    {
        if (example is null)
        {
            return [new MissingCondition(new BodyValue(pointer))];
        }

        if (JsonText.Members(example) is { } members)
        {
            return Members(pointer, reference is null ? null : JsonText.Members(reference), members);
        }

        return JsonText.Elements(example) is null ? [Condition(new BodyValue(pointer), ReplayedRequest.Text(example))] : [null];
    }

    private static IEnumerable<IDispatchCondition?> Members(
        string pointer, OrderedDictionary<string, ExampleValue>? reference, OrderedDictionary<string, ExampleValue> example) =>
        (reference?.Keys ?? Enumerable.Empty<string>()).Union(example.Keys)
            .SelectMany(name => Body(JsonPointer.Child(pointer, name), reference?.GetValueOrDefault(name), example.GetValueOrDefault(name)));
}
