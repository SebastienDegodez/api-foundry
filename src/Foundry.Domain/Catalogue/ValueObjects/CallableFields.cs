using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The fields of a request a person fills by name (FR-501), first-class collection: its query, its headers and its body, a
/// member of an object by its path (<c>--billing.city</c>), an array of objects whole. The path is filled in order, and a
/// header the client writes itself is never asked.
/// </summary>
public sealed class CallableFields
{
    /// <summary>The headers OpenAPI leaves out of the parameters: the client, or a security scheme, writes them.</summary>
    private static string[] WrittenByTheClient => ["accept", "content-type", "authorization"];

    private readonly IReadOnlyList<CallableField> named;
    private readonly bool withBody;

    public CallableFields(IEnumerable<CallableField> fields)
    {
        IReadOnlyList<CallableField> declared = [.. fields.Where(field => field.Spot.Place != CallPlace.Path && !field.Spot.IsOfItems() && !IsWrittenByTheClient(field.Spot))];
        named = declared;
        withBody = declared.Any(field => field.Spot.Place == CallPlace.Body);
    }

    /// <summary>Refuses a field no request carries, one the contract does not declare, then the absence of one it requires.</summary>
    internal void Require(CallArguments arguments)
    {
        var settable = Settable();
        if (named.FirstOrDefault(field => field.Spot.IsNeverSent() && (field.Rule.Required || IsGivenTo(field, settable, arguments))) is { } never)
        {
            throw new CallArgumentRefusedException(CallArgumentFlaw.NeverSent, "--" + never.Spot.Name);
        }
        if (arguments.Options.FirstOrDefault(option => settable.All(field => field.Spot.Name != option.Name)) is { } unknown)
        {
            throw new CallArgumentRefusedException(CallArgumentFlaw.Unknown, "--" + unknown.Name);
        }
        var missing = settable.Where(field => IsAwaited(field, arguments) && arguments.TextsOf(field.Spot.Name).Count == 0).Select(field => "--" + field.Spot.Name).Distinct().ToList();
        if (missing.Count > 0)
        {
            throw new CallArgumentRefusedException(CallArgumentFlaw.Missing, string.Join(", ", missing));
        }
    }

    /// <summary>Whether a call can carry all the contract requires: no request to a mock carries a cookie, nor some headers.</summary>
    internal bool CanBeSent() => !named.Any(field => field.Spot.IsNeverSent() && field.Rule.Required);

    /// <summary>The fields a person may fill, in the order of the contract, each with whether every call gives it.</summary>
    internal ValueList<OperationArgument> Arguments()
    {
        var nothing = new CallArguments([], []);
        return [.. Settable().Select(field => new OperationArgument(field.Spot, IsAwaited(field, nothing)))];
    }

    /// <summary>Whether the field is an array of plain values, typed once per item.</summary>
    internal bool IsRepeated(CallableSpot spot) => named.Any(field => field.Spot == spot && field.Rule.Type.Kind.IsListOfPlainValues());

    /// <summary>The values given to the fields of this place, in the order of the contract.</summary>
    internal ValueList<CallMember> Filled(CallPlace place, CallArguments arguments) =>
        [.. named.Where(field => field.Spot.Place == place).SelectMany(field => field.Filled(arguments.TextsOf(field.Spot.Name)))];

    /// <summary>The body the arguments give; none when the operation takes none.</summary>
    internal CallObject? Body(CallArguments arguments) =>
        withBody
            ? Filled(CallPlace.Body, arguments).Aggregate(new CallObject([]), (body, member) => body.With(member.Name.Split('.'), member.Value))
            : null;

    /// <summary>The fields typed themselves that a request to a mock carries.</summary>
    private List<CallableField> Settable() => [.. named.Where(field => IsLeaf(field) && !field.Spot.IsNeverSent())];

    /// <summary>Whether the person gave this field, and no other of the same name takes what they gave.</summary>
    private static bool IsGivenTo(CallableField field, List<CallableField> settable, CallArguments arguments) =>
        arguments.TextsOf(field.Spot.Name).Count > 0 && settable.All(other => other.Spot.Name != field.Spot.Name);

    private static bool IsWrittenByTheClient(CallableSpot spot) =>
        spot.Place == CallPlace.Header && WrittenByTheClient.Contains(spot.Name, StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether the field is typed itself: an object whose members are declared is typed member by member.</summary>
    private bool IsLeaf(CallableField field) => !named.Any(other => other.Spot.IsUnder(field.Spot));

    /// <summary>Whether the contract requires the field here: a member of an object left out is not asked.</summary>
    private bool IsAwaited(CallableField field, CallArguments arguments) =>
        field.Rule.Required
        && named.Where(parent => field.Spot.IsUnder(parent.Spot)).All(parent => parent.Rule.Required || arguments.ReachUnder(parent.Spot.Name));
}
