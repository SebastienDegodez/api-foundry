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

    /// <summary>The content of its first declared media type, if any.</summary>
    public DeclaredContent? Content() => Contents.Content;

    /// <summary>Every media type it declares, in contract order.</summary>
    public ValueList<MediaType> MediaTypes() => Contents.MediaTypes;

    /// <summary>What stands for the response of a message, which nothing answers: no status, no content.</summary>
    internal static ResponseSpecification Unanswered() => new(string.Empty, null, []);

    internal bool IsUnanswered() => Status.Length == 0;

    /// <summary>Whether an example takes it for a valid value: a 2xx, or no answer at all for a message.</summary>
    internal bool IsSuccess() => Status.StartsWith('2') || IsUnanswered();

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
    /// declares several (<see cref="DeclaredContents.Negotiated"/>), and the nominal response; for an error whose contents
    /// impose no body of their own, the Problem Details in the media type they leave to it (#625).
    /// </summary>
    internal ExampleExchange Exchange(ExampleRequest request, ExampleValues values) =>
        Problem(request, values) is { } problem
            ? new(request.Asking(Contents.ProblemNegotiated()), new ExampleResponse(Status, new Payload(Contents.ProblemMediaType(), values.Deduced(problem))))
            : new(request.Asking(Contents.Negotiated()), Nominal(values));

    /// <summary>
    /// The Problem Details of an example of this response, when its status names an error (<see cref="ReasonPhrases"/>)
    /// and its contents leave its body to them (#625); none otherwise.
    /// </summary>
    private ProblemDetails? Problem(ExampleRequest request, ExampleValues values) =>
        values.Problem(Status, request) is { } problem && Contents.LeavesToProblemDetails(problem.Body()) ? problem : null;

    /// <summary>The response of an example taking this response: same status, nominal payload.</summary>
    internal ExampleResponse Nominal(ExampleValues values) => new(Status, Contents.NominalPayload(values, Status));
}
