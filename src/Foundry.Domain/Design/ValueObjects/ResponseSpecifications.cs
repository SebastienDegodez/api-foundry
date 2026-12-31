using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>Every response an operation declares, in contract order.</summary>
public sealed class ResponseSpecifications
{
    private const string BadRequest = "400";
    private const string Unprocessable = "422";
    private const string Default = "default";
    private const string Range = "XX";

    private readonly IReadOnlyList<ResponseSpecification> responses;
    private readonly DeclaredHeaders headers;

    /// <summary>Responses that declare no header.</summary>
    public ResponseSpecifications(IReadOnlyList<ResponseSpecification> responses)
        : this(responses, DeclaredHeaders.None())
    {
    }

    /// <summary>The responses and the headers each status declares (E2.9).</summary>
    public ResponseSpecifications(IReadOnlyList<ResponseSpecification> responses, DeclaredHeaders headers)
    {
        this.responses = [.. responses];
        this.headers = headers;
    }

    /// <summary>What a message gives in place of responses: nothing answers it.</summary>
    internal static ResponseSpecifications OneWay() => new([ResponseSpecification.Unanswered()]);

    /// <summary>Whether nothing answers: a message, not a call.</summary>
    internal bool AreOneWay() => responses.Any(response => response.IsUnanswered());

    /// <summary>Whether they are the answers of a GraphQL API: an argument <c>stream</c> asks them for no event stream.</summary>
    internal bool AreOfGraphQl() => responses.Any(response => response.MediaTypes().Contains(MediaType.GraphQl));

    /// <summary>The status of each declared response, in contract order.</summary>
    internal ValueList<string> Statuses() => responses.Select(response => response.Status).ToValueList();

    /// <summary>
    /// The declared response a call answered with that status takes: the one of its code, else of its range (<c>4XX</c>),
    /// else <c>default</c>; none when the operation declares none of them (E2.9).
    /// </summary>
    internal ResponseSpecification? Answering(string status) =>
        new[] { status, status[..Math.Min(1, status.Length)] + Range, Default }
            .SelectMany(declared => responses.Where(response => string.Equals(response.Status, declared, StringComparison.OrdinalIgnoreCase)).Take(1))
            .FirstOrDefault();

    /// <summary>Whether it declares a response of that status (#626).</summary>
    internal bool Declares(string status) => responses.Any(response => response.HasStatus(status));

    /// <summary>Whether the response the call takes declares that header.</summary>
    internal bool DeclaresHeader(ResponseSpecification response, string name) => headers.Declares(response.Status, name);

    internal IEnumerable<string> FieldNames() => responses.Select(response => response.Content()).OfType<DeclaredContent>()
        .Select(content => content.Body.Schema).OfType<SchemaSpecification>()
        .SelectMany(schema => schema.FieldNames());

    /// <summary>The first declared success response (2xx), the one a nominal example takes.</summary>
    internal ResponseSpecification? Nominal() => responses.FirstOrDefault(response => response.IsSuccess());

    /// <summary>The declared error responses, in contract order.</summary>
    internal IEnumerable<ResponseSpecification> Errors() => responses.Where(response => response.IsError());

    /// <summary>
    /// The scalar fields of the object body the response of that status declares, in contract order; none when it declares
    /// no such body (E2.16).
    /// </summary>
    internal IReadOnlyList<RequestField> BodyFields(string status) =>
        BodySchema(status)?.BodyFields(FieldPath.Root()) ?? [];

    /// <summary>The scalar fields the response body of that status always carries.</summary>
    internal IReadOnlyList<RequestField> RequiredBodyFields(string status) =>
        BodySchema(status)?.RequiredBodyFields(FieldPath.Root()) ?? [];

    /// <summary>Whether one of them describes an event stream.</summary>
    internal bool DescribeStream() => responses.Any(response => response.DescribesStream());

    /// <summary>
    /// The validation error response: the first declared <c>400</c>, else the first declared <c>422</c>; it receives the
    /// negatives (E1.17) and the invalid values of the catalogue techniques (E1.2). None is invented.
    /// </summary>
    internal ResponseSpecification? Validation() => new[] { BadRequest, Unprocessable }
        .SelectMany(status => responses.Where(response => response.HasStatus(status)).Take(1))
        .FirstOrDefault();

    private SchemaSpecification? BodySchema(string status) =>
        responses.FirstOrDefault(response => response.HasStatus(status))?.Content()?.Body.Schema;
}
