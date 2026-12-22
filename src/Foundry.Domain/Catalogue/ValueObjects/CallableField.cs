using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A field of the request of an operation a person can fill from the command line (FR-501): where it goes, and what the contract asks of it.</summary>
public sealed record CallableField(CallableSpot Spot, CallableRule Rule)
{
    /// <summary>The values these texts give the field; none when it is not given.</summary>
    internal ValueList<CallMember> Filled(ValueList<string> texts) =>
        texts.Count == 0 ? [] : [new CallMember(Spot.Name, Rule.Type.ValueOf(Spot.Name, texts))];
}

/// <summary>Where a field of a request goes: its place and its name (<c>amount</c>, <c>billing.city</c> for a member of a member).</summary>
public sealed record CallableSpot(CallPlace Place, string Name)
{
    private const string OfItems = "[].";

    /// <summary>The headers that carry an identity, name the host or serve one connection: none is given to a mock.</summary>
    private static readonly string[] NeverSentHeaders =
        ["proxy-authorization", "cookie", "cookie2", "host", "connection", "keep-alive", "proxy-connection", "te", "trailer", "transfer-encoding", "upgrade", "content-length", "expect"];

    /// <summary>Whether no request to a mock carries the field: a cookie, or a header of the connection.</summary>
    internal bool IsNeverSent() =>
        Place == CallPlace.Cookie || (Place == CallPlace.Header && NeverSentHeaders.Contains(Name, StringComparer.OrdinalIgnoreCase));

    /// <summary>Whether the field belongs to the items of an array, which is given whole.</summary>
    internal bool IsOfItems() => Name.Contains(OfItems, StringComparison.Ordinal);

    /// <summary>Whether this field is a member of that one, at any depth.</summary>
    internal bool IsUnder(CallableSpot other) => Place == other.Place && Name.StartsWith(other.Name + ".", StringComparison.Ordinal);
}

/// <summary>The places of a request: the command line fills each but the cookies.</summary>
public enum CallPlace
{
    Path,
    Query,
    Header,
    Cookie,
    Body,
}

/// <summary>What the contract asks of a field: whether it is required, and its type.</summary>
public sealed record CallableRule(bool Required, CallableType Type);
