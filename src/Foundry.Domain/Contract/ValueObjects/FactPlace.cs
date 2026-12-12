using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// Where a fact of a contract's shape sits (E1.14): the operation (<c>POST /orders</c>), then <c>request</c> or the
/// response status (<c>201</c>), then the place and name of a parameter (<c>query</c>, <c>limit</c>) or <c>body</c> and
/// the names of the properties, <c>[]</c> for the items of an array.
/// </summary>
public sealed record FactPlace
{
    private const string RequestSegment = "request";
    private const char Between = '\u0000';

    public FactPlace(IEnumerable<string> segments) => Segments = [.. segments];

    public IReadOnlyList<string> Segments { get; }

    /// <summary>A response from its status on; a request otherwise, the operation itself included.</summary>
    public MessageFlow Flow => Segments.Count < 2 || Segments[1] == RequestSegment ? MessageFlow.Request : MessageFlow.Response;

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
