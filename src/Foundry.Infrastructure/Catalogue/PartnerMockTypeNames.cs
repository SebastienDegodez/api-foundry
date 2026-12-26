using System.Text.RegularExpressions;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The names of the schemas in the contract of a mock (FR-604, FR-602, NFR-07), after which the client of a partner names its
/// types. A schema keeps its own, unless it cites what a text for this partner may not (a team, a repository, a masked field or
/// operation) or a schema of the contract this partner never receives, one only a masked part uses for instance. It then takes
/// the name of its place, which the partner reads anyway: the operation and its part, or the schema that holds it, then the
/// fields down to it (<c>Schema_RefundsCreateResponse201</c>, <c>Schema_Refund_Owner</c>). That name says nothing of the one it
/// stands for, and no other operation nor schema changes it. No name kept reads as one of a place: one that starts so is withheld too.
/// </summary>
internal sealed partial class PartnerMockTypeNames
{
    private const string Start = "Schema";

    private readonly Func<string, bool> tells;
    private readonly InternalNames unread;
    private readonly HashSet<string> given = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> judged = new(StringComparer.Ordinal);

    private PartnerMockTypeNames(Func<string, bool> tells, InternalNames unread)
    {
        this.tells = tells;
        this.unread = unread;
    }

    /// <summary>The names before it is known which schemas this partner receives.</summary>
    internal static PartnerMockTypeNames Declared(Func<string, bool> tells) => new(tells, InternalNames.Of([], []));

    /// <summary>The names once it is known: a schema never received tells nothing by a word the partner reads in a field.</summary>
    internal static PartnerMockTypeNames Of(ContractNode root, Func<string, bool> tells, PartnerMockSchemas received) =>
        new(tells, InternalNames.Of(
            (root.Child("components")?.Child(PartnerMockSchemas.Kind)?.Entries() ?? []).Select(schema => schema.Key).Except(received.Received),
            received.Fields));

    /// <summary>Whether a schema of this name is named by its place; so is one that is no name of a component, which Kiota or Microcks may refuse.</summary>
    internal bool Withholds(string name) => judged.TryGetValue(name, out var withheld) ? withheld : judged[name] = IsWithheld(name);

    private bool IsWithheld(string name) =>
        !ComponentName().IsMatch(name) || Letters(name).StartsWith(Start, StringComparison.OrdinalIgnoreCase) || tells(name) || unread.ToldBy(name);

    /// <summary>The name of this place, never given twice: two schemas may stand at the same one, as the members of a <c>oneOf</c>.</summary>
    internal string OfPlace(string holder, string path)
    {
        var fields = Letters(path.Replace("[]", " item", StringComparison.Ordinal).Replace("*", "value", StringComparison.Ordinal));
        var place = Start + "_" + Letters(holder) + (fields.Length > 0 ? "_" + fields : string.Empty);
        var name = place;
        for (var other = 2; !given.Add(name); other++)
        {
            name = place + "_or" + other.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return name;
    }

    /// <summary>The words of a text, each with a capital, one after the other: <c>refunds.create body</c> gives <c>RefundsCreateBody</c>.</summary>
    private static string Letters(string text) => string.Concat(Word().Matches(text).Select(word => char.ToUpperInvariant(word.Value[0]) + word.Value[1..]));

    [GeneratedRegex(@"\A[A-Za-z0-9._-]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex ComponentName();

    [GeneratedRegex("[A-Za-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex Word();
}
