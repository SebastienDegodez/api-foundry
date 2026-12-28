using System.Globalization;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The form a card must have to be published: the required fields of <c>AgentCard</c>, <c>AgentInterface</c> and <c>AgentSkill</c> in the A2A
/// format, identifiers of skills that differ, and no authentication required that the card does not define. Only the form: Foundry never calls the agent.
/// </summary>
internal static class AgentCardForm
{
    /// <summary>The most faults told at once: a team corrects these, then reads the next ones.</summary>
    private const int Most = 20;

    internal static IEnumerable<CardFault> FaultsOf(CardField card) => card.Value switch
    {
        CardValue.NotJson broken => [new CardFault(broken.Line.ToString(CultureInfo.InvariantCulture), CardExpectation.Json)],
        CardValue.Members => FieldFaults(card).Take(Most),
        _ => [card.Expects(CardExpectation.Structure)],
    };

    private static IEnumerable<CardFault> FieldFaults(CardField card) =>
    [
        .. Texts(card, "name", "description", "version"),
        .. ObjectAt(card.Field("capabilities")),
        .. TextsIn(card.Field("defaultInputModes")),
        .. TextsIn(card.Field("defaultOutputModes")),
        .. Listed(card.Field("supportedInterfaces"), address => Texts(address, "url", "protocolBinding", "protocolVersion")),
        .. Listed(card.Field("skills"), skill => [.. Texts(skill, "id", "name", "description"), .. TextsIn(skill.Field("tags"))]),
        .. RepeatedIdentifiers(card.Field("skills")),
        .. Schemes(card.Field("securitySchemes")),
        .. Requirements(card),
        .. Undefined(card),
    ];

    private static IEnumerable<CardFault> Texts(CardField holder, params string[] names) => names.SelectMany(name => TextAt(holder.Field(name)));

    private static IEnumerable<CardFault> TextAt(CardField field) => string.IsNullOrWhiteSpace(field.Text()) ? [field.Expects(CardExpectation.Text)] : [];

    private static IEnumerable<CardFault> ObjectAt(CardField field) => field.IsObject() ? [] : [field.Expects(CardExpectation.Structure)];

    private static IEnumerable<CardFault> TextsIn(CardField list) => Listed(list, TextAt);

    private static IEnumerable<CardFault> Listed(CardField list, Func<CardField, IEnumerable<CardFault>> faults) =>
        list.Elements() is { Count: > 0 } elements ? elements.SelectMany(faults) : [list.Expects(CardExpectation.FilledList)];

    private static IEnumerable<CardFault> RepeatedIdentifiers(CardField skills) => skills.Elements()
        .Select(skill => skill.Field("id"))
        .Where(id => id.Text().Length > 0)
        .GroupBy(id => id.Text(), StringComparer.Ordinal)
        .SelectMany(same => same.Skip(1))
        .Select(id => id.Expects(CardExpectation.UniqueIdentifier));

    /// <summary>The means of authentication are optional; declared, each is an object by its name.</summary>
    private static IEnumerable<CardFault> Schemes(CardField schemes) =>
        schemes.IsDeclared() ? [.. ObjectAt(schemes), .. schemes.Fields().SelectMany(scheme => ObjectAt(scheme.Field))] : [];

    /// <summary>What is required is optional; declared, it is a list, so that none is taken for « no authentication ».</summary>
    private static IEnumerable<CardFault> Requirements(CardField card) => Requiring(card)
        .Where(requirements => requirements.IsDeclared() && !requirements.IsList())
        .Select(requirements => requirements.Expects(CardExpectation.List));

    /// <summary>Where a card requires means of authentication: for all it does, or for one of its skills.</summary>
    private static IEnumerable<CardField> Requiring(CardField card) =>
        card.Field("skills").Elements().Prepend(card).Select(holder => holder.Field("securityRequirements"));

    /// <summary>The means of authentication the card, or one of its skills, requires without defining them.</summary>
    private static IEnumerable<CardFault> Undefined(CardField card)
    {
        var defined = card.Field("securitySchemes").Fields().Select(scheme => scheme.Name).ToHashSet(StringComparer.Ordinal);
        return Requiring(card)
            .SelectMany(requirements => requirements.Elements())
            .SelectMany(requirement => UndefinedIn(requirement, defined));
    }

    /// <summary>An empty requirement asks for nothing; any other names its means under <c>schemes</c>.</summary>
    private static IEnumerable<CardFault> UndefinedIn(CardField requirement, HashSet<string> defined) => requirement.Value is CardValue.Members { Fields.Count: 0 }
        ? []
        : [.. ObjectAt(requirement.Field("schemes")), .. requirement.Field("schemes").Fields().Where(scheme => !defined.Contains(scheme.Name)).Select(scheme => scheme.Field.Expects(CardExpectation.DefinedScheme))];
}
