using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A declared response: status as text, as APIExamples v1alpha1 requires, and its declared contents: the content of its
/// first declared media type, and every media type it declares, in contract order.
/// </summary>
public sealed record ResponseSpecification(string Status, DeclaredContents Contents)
{
    public ResponseSpecification(string status, DeclaredContent? content, ValueList<MediaType> mediaTypes)
        : this(status, new DeclaredContents(content, mediaTypes))
    {
    }

    /// <summary>A response that declares its content's media type only, if any.</summary>
    public ResponseSpecification(string status, DeclaredContent? content)
        : this(status, content, content is null ? [] : new[] { content.MediaType }.ToValueList())
    {
    }

    /// <summary>The content of its first declared media type, if any.</summary>
    public DeclaredContent? Content() => Contents.Content;

    /// <summary>Every media type it declares, in contract order.</summary>
    public ValueList<MediaType> MediaTypes() => Contents.MediaTypes;

    internal bool IsSuccess() => Status.StartsWith('2');

    /// <summary>
    /// Whether it is an error response an example can reproduce: a three-digit status in 4xx or 5xx; <c>default</c> and
    /// ranges such as <c>4XX</c> are not.
    /// </summary>
    internal bool IsError() =>
        Status.Length == 3 && Status[0] is '4' or '5' && char.IsAsciiDigit(Status[1]) && char.IsAsciiDigit(Status[2]);

    internal bool HasStatus(string other) => Status == other;

    /// <summary>Whether it describes an event stream (<c>text/event-stream</c>).</summary>
    internal bool DescribesStream() => Contents.DescribesStream();

    /// <summary>
    /// The exchange of an example taking this response: the request, asking for the media type of its content when it
    /// declares several (<see cref="DeclaredContents.Negotiated"/>), and the nominal response.
    /// </summary>
    internal ExampleExchange Exchange(ExampleRequest request, ExampleValues values) =>
        new(request.Asking(Contents.Negotiated()), Nominal(values));

    /// <summary>The response of an example taking this response: same status, nominal payload.</summary>
    internal ExampleResponse Nominal(ExampleValues values) => new(Status, Contents.NominalPayload(values, Status));
}
