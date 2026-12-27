using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The request of an example: its parameters, with the headers it sends, and its optional body.</summary>
public sealed record ExampleRequest(ExampleParameters Parameters, ExampleValue? Body)
{
    /// <summary>The same request asking for that media type by <c>Accept</c>; the same request without one.</summary>
    internal ExampleRequest Asking(MediaType? mediaType) => mediaType is null ? this : this with { Parameters = Parameters.Accepting(mediaType) };

    /// <summary>The same request with the body field at <c>path</c> set to <c>value</c>.</summary>
    internal ExampleRequest WithBodyField(FieldPath path, ExampleValue value) => new(Parameters, Body?.Replaced(path, value));

    /// <summary>The path it asks for, the template of <paramref name="operation"/> filled with its parameters.</summary>
    internal string Path(OperationKey operation) => Parameters.Filled(operation.Value[(operation.Value.IndexOf(' ', StringComparison.Ordinal) + 1)..]);

    /// <summary>
    /// What it sends to the operation as one text: two examples of the operation with the same one are the same request for the
    /// mock. <c>Accept</c> is left out: it never picks the example that answers (<see cref="RequestDifferences"/>).
    /// </summary>
    internal string Sent(OperationKey operation) => string.Join('\n', [operation.Value, .. Parameters.Sent(), Body?.Json ?? string.Empty]);

    /// <summary>Whether its body sets <c>stream</c> to <c>true</c>.</summary>
    internal bool AsksForStream() =>
        Body is { } value && JsonMembers.Of(value.Json).Member(RequestSpecification.Stream) == "true";
}
