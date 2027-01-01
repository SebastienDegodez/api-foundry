using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// Where a fact of a contract's shape sits (E1.14): the operation (<c>POST /orders</c>), then <c>request</c> or the
/// response status (<c>201</c>), then the place and name of a parameter (<c>query</c>, <c>limit</c>) or <c>body</c> and
/// the names of the properties, <c>[]</c> for the items of an array. For an Events API: the side of a channel
/// (<c>SEND orders/created</c>, <c>RECEIVE orders/cancel</c>), then <c>sends</c> or <c>receives</c>, the message, and
/// <c>payload</c> or <c>header</c> with the names of the fields. For a GraphQL API: an operation (<c>QUERY film</c>) or a type
/// (<c>TYPE Film</c>), then <c>input</c> for what the client sends or <c>output</c> for what it reads, then the names of the fields,
/// <c>()</c> before that of an argument. For a gRPC service: a method (<c>METHOD CreateRefund</c>), or a message or an enumeration it uses
/// (<c>MESSAGE RefundRequest</c>, <c>ENUM Status</c>), then <c>sent</c> for what the client sends, <c>received</c> for what it receives or <c>both</c> for a type it sends and receives, then the name of the field or of the value.
/// </summary>
public sealed record FactPlace
{
    private const string RequestSegment = "request";
    private const string SendsSegment = "sends";
    private const string ReceivesSegment = "receives";
    private const string SendsKey = "SEND ";
    private const string ReceivesKey = "RECEIVE ";
    private const string UnsaidKey = "CHANNEL ";
    private const string SentSegment = "input";
    private const string ReadSegment = "output";
    private const string ArgumentsSegment = "()";
    private const string TypeKey = "TYPE ";
    private const string AskedSegment = "sent";
    private const string AnsweredSegment = "received";
    private const string BothSegment = "both";
    private const string NumberedSegment = "=";
    private const string MethodKey = "METHOD ";
    private const string MessageKey = "MESSAGE ";
    private const string EnumerationKey = "ENUM ";
    private const char Between = '\u0000';

    public FactPlace(IEnumerable<string> segments) => Segments = [.. segments];

    public IReadOnlyList<string> Segments { get; }

    /// <summary>
    /// A response from its status on, and a message the API sends; a request otherwise, a message the API receives and the
    /// operation itself included. In a GraphQL schema, what the client sends is a request, the argument of a field it reads included. A type the client of a gRPC
    /// service sends and receives is in both.
    /// </summary>
    public MessageFlow Flow => Segments switch
    {
        [_] or [_, RequestSegment or ReceivesSegment or SentSegment or AskedSegment, ..] or [_, ReadSegment, _, ArgumentsSegment, ..] => MessageFlow.Request,
        [_, BothSegment, ..] => MessageFlow.Both,
        _ => MessageFlow.Response,
    };

    /// <summary>The operation, written <c>VERB /path</c>.</summary>
    public string Operation => Segments[0];

    /// <summary><c>request</c>, the response status, or empty for the operation itself.</summary>
    public string Part => Segments.Skip(1).FirstOrDefault() ?? string.Empty;

    /// <summary>The segments under the part: the parameter or the body's properties.</summary>
    public IReadOnlyList<string> Location => [.. Segments.Skip(2)];

    /// <summary>Its segments, each apart (FR-301): the place in the canonical text of a shape.</summary>
    public string Canonical() => string.Join(Between, Segments);

    /// <summary>The place of an operation.</summary>
    public static FactPlace Of(OperationKey operation) => new([operation.Value]);

    /// <summary>The place of a channel on the side the API sends on.</summary>
    public static FactPlace OfSent(string address) => new([SendsKey + address]);

    /// <summary>The place of a channel on the side the API receives on.</summary>
    public static FactPlace OfReceived(string address) => new([ReceivesKey + address]);

    /// <summary>The place of a channel whose direction the contract does not say.</summary>
    public static FactPlace OfUnsaid(string address) => new([UnsaidKey + address]);

    /// <summary>The two sides a channel whose direction the contract does not say may be; none for any other place.</summary>
    public IReadOnlyList<FactPlace> Sides() => Operation.StartsWith(UnsaidKey, StringComparison.Ordinal)
        ? [OfSent(Operation[UnsaidKey.Length..]), OfReceived(Operation[UnsaidKey.Length..])]
        : [];

    /// <summary>The place of a message of this side of a channel.</summary>
    public FactPlace Message(string name) =>
        Then(Operation.StartsWith(ReceivesKey, StringComparison.Ordinal) ? ReceivesSegment : SendsSegment).Then(name);

    /// <summary>The place of a type of a GraphQL schema.</summary>
    public static FactPlace OfType(string name) => new([TypeKey + name]);

    /// <summary>The place of a method of a gRPC service.</summary>
    public static FactPlace OfMethod(string name) => new([MethodKey + name]);

    /// <summary>The place of a message of a gRPC service.</summary>
    public static FactPlace OfMessage(string name) => new([MessageKey + name]);

    /// <summary>The place of an enumeration of a gRPC service.</summary>
    public static FactPlace OfEnumeration(string name) => new([EnumerationKey + name]);

    /// <summary>The place of this value of an enumeration of a gRPC service: under an equal sign, which no field is.</summary>
    public FactPlace Numbered(string value) => Then(NumberedSegment).Then(value);

    /// <summary>The place of the type of a gRPC service a member of it is in.</summary>
    internal FactPlace Holding() => new(Segments.Take(2));

    /// <summary>Whether it is in a type of a GraphQL schema or of a gRPC service, rather than in an operation.</summary>
    public bool IsOfAType() => KeyOfType() is not null;

    /// <summary>The name of the type it is in; none in an operation.</summary>
    public string? TypeName() => KeyOfType() is { } key ? Operation[key.Length..] : null;

    /// <summary>Whether it is that of a type of a gRPC service itself, as the client sends or receives it, rather than that of a part of it.</summary>
    internal bool IsAType() => Segments.Count == 2 && IsOfAType();

    /// <summary>Whether both are types described alike: two messages, or two enumerations.</summary>
    internal bool IsOfTheKindOf(FactPlace other) => KeyOfType() == other.KeyOfType();

    /// <summary>What comes before the name of the type it is in; none in an operation.</summary>
    private string? KeyOfType() => new[] { TypeKey, MessageKey, EnumerationKey }.FirstOrDefault(key => Operation.StartsWith(key, StringComparison.Ordinal));

    /// <summary>The place of the operation or of the type it is in.</summary>
    public FactPlace Whole() => new([Operation]);

    /// <summary>What the client sends to this operation, or as this type.</summary>
    public FactPlace Sent() => Then(SentSegment);

    /// <summary>What the client reads from this operation, or of this type.</summary>
    public FactPlace Read() => Then(ReadSegment);

    /// <summary>What the client of a gRPC service sends to this method, or as this type.</summary>
    public FactPlace Asked() => Then(AskedSegment);

    /// <summary>What the client of a gRPC service receives from this method, or as this type.</summary>
    public FactPlace Answered() => Then(AnsweredSegment);

    /// <summary>What the client of a gRPC service both sends and receives as this type.</summary>
    public FactPlace AskedAndAnswered() => Then(BothSegment);

    /// <summary>The argument of this name, of the operation or of the field at this place.</summary>
    public FactPlace Argument(string name) => Then(ArgumentsSegment).Then(name);

    /// <summary>Whether this other place, under this one, is that of an argument of what is here, or in it.</summary>
    internal bool HasAsArgument(FactPlace other) => other.Segments.Skip(Segments.Count).Contains(ArgumentsSegment);

    /// <summary>The request of this operation's place.</summary>
    public FactPlace Request() => Then(RequestSegment);

    /// <summary>The response of this status, of this operation's place.</summary>
    public FactPlace Response(string status) => Then(status);

    /// <summary>The place one segment under this one.</summary>
    public FactPlace Then(string segment) => new([.. Segments, segment]);

    /// <summary>Whether this place is the other or starts it.</summary>
    public bool Encloses(FactPlace other) => other.Segments.Take(Segments.Count).SequenceEqual(Segments);

    /// <summary>This place and every place that starts it, the shortest first.</summary>
    public IReadOnlyList<FactPlace> Enclosing() =>
        [.. Enumerable.Range(1, Segments.Count).Select(length => new FactPlace(Segments.Take(length)))];

    /// <summary>The place this one is directly under; the operation's own place for itself.</summary>
    public FactPlace Parent() => new(Segments.Take(Math.Max(1, Segments.Count - 1)));

    /// <summary>This place, under <paramref name="from"/>, moved under <paramref name="to"/>.</summary>
    public FactPlace Relocated(FactPlace from, FactPlace to) => new([.. to.Segments, .. Segments.Skip(from.Segments.Count)]);

    /// <summary>
    /// The place of an alternative of <c>oneOf</c> or <c>anyOf</c> under this one: a marker segment (<c>[oneOf]</c>),
    /// then its name, as <c>[]</c> marks the items of an array.
    /// </summary>
    public FactPlace Alternative(string keyword, string name) => Then("[" + keyword + "]").Then(name);

    /// <summary>The place of the schema whose alternative this place is.</summary>
    public FactPlace Offering() => Parent().Parent();

    public bool Equals(FactPlace? other) => other is not null && Segments.SequenceEqual(other.Segments);

    public override int GetHashCode() => Segments.Aggregate(0, (hash, segment) => HashCode.Combine(hash, segment));
}
