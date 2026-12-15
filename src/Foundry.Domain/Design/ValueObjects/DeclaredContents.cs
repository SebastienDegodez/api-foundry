using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What a declared response carries: the content of its first declared media type, if any, and every media type it
/// declares, in contract order.
/// </summary>
public sealed record DeclaredContents(DeclaredContent? Content, ValueList<MediaType> MediaTypes)
{
    /// <summary>Whether it describes an event stream (<c>text/event-stream</c>).</summary>
    internal bool DescribesStream() => MediaTypes.Contains(MediaType.EventStream);

    /// <summary>
    /// The media type an example asks for by <c>Accept</c>: the one of its content, when it declares several, so that
    /// Microcks does not serve another (<c>application/json</c> beside <c>text/xml</c>); none otherwise.
    /// </summary>
    internal MediaType? Negotiated() => MediaTypes.Count > 1 ? Content?.MediaType : null;

    /// <summary>
    /// Whether an error response leaves its body to Problem Details (#625): it declares no content, or a content that
    /// imposes no body of its own (<see cref="DeclaredContent.LeavesToProblemDetails"/>).
    /// </summary>
    internal bool LeavesToProblemDetails(ExampleValue problem) => Content?.LeavesToProblemDetails(problem) ?? true;

    /// <summary>
    /// The media type of a Problem Details body: <c>application/problem+json</c> when it declares none, or declares it;
    /// the media type it declares otherwise.
    /// </summary>
    internal MediaType ProblemMediaType() =>
        MediaTypes.Count == 0 || MediaTypes.Contains(MediaType.ProblemJson) ? MediaType.ProblemJson : MediaTypes[0];

    /// <summary>The media type an example of a Problem Details body asks for by <c>Accept</c>, when it declares several.</summary>
    internal MediaType? ProblemNegotiated() => MediaTypes.Count > 1 ? ProblemMediaType() : null;

    /// <summary>The nominal payload of its content in a response of <paramref name="status"/>, if any.</summary>
    internal Payload? NominalPayload(ExampleValues values, string status) => Content?.NominalPayload(values, status);
}
