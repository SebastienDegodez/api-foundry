using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.ContractAudits;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The words of the page of an operation, chosen as the page chooses them (webui <c>operations.ts</c>) and not yet said in
/// a language (<see cref="Phrase"/>): the type of a field in the person's words (« entier en centimes »), its rules
/// (« requis · de 1 à 99 999 999 »), a number grouped as the language groups it, the card of the API, the date of the
/// last verification, an example reviewed or accepted by the team's rule, the traffic counted of the API, of the operation
/// and of each field (« 1 102 sur 1 284 appels », EP-001-S11). Only the hours differ: the page writes the
/// person's time, the context UTC, said so.
/// </summary>
internal static partial class OperationContextWords
{
    private const long MinutesADay = 24 * 60;
    private const string Inset = "  ";

    [GeneratedRegex(@"^(-?)(\d+)(?:\.(\d+))?$")]
    private static partial Regex Number { get; }

    [GeneratedRegex(@"\B(?=(?:\d{3})+(?!\d))")]
    private static partial Regex Thousands { get; }

    private static Phrase Label(string key, params Phrase[] parameters) => Phrase.Label(key, parameters);

    /// <summary>« payments-team · version 2.3.0 »: the owner as the catalogue names it, and the version in force.</summary>
    public static Phrase Card(ApiOwner owner, string version) => Label("ui.operations.card.line", OwnerText(owner), version);

    /// <summary>« vérifié le 2026-12-09 10:20 UTC », then « · ancienne » once stale.</summary>
    public static Phrase Verified(DateTimeOffset at, bool stale)
    {
        var verified = Label("ui.operations.verified", Label("operation.context.utc", at.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)));
        return stale ? Label("ui.operations.stale", verified) : verified;
    }

    /// <summary>
    /// « 12 opérations observées sur 14 · comptes du 2026-12-09 08:30 UTC · vu il y a 2 h »: the operations of the API
    /// observed, as its card says them (EP-001-S11), a dated fact and never an alert.
    /// </summary>
    public static Phrase ApiTraffic(ApiTrafficViewModel traffic)
    {
        var form = traffic.Observed switch
        {
            0 => "zero",
            1 => "one",
            _ => "many",
        };
        return Dated(Label("ui.operations.traffic.card." + form, Whole(traffic.Observed), Whole(traffic.Operations)), traffic.CountedAt, traffic.Age, traffic.Stale);
    }

    /// <summary>
    /// « 1 284 appels observés · comptes du … », or « opération non observée · comptes du … » when no call of it was counted:
    /// the traffic of the operation above its fields, as the page says it (EP-001-S11).
    /// </summary>
    public static Phrase OperationTraffic(OperationTrafficViewModel traffic)
    {
        var calls = traffic.Observed
            ? Label(traffic.Calls == 1 ? "ui.operations.traffic.observed.one" : "ui.operations.traffic.observed.many", NumberText(Whole(traffic.Calls)))
            : Label("ui.operations.traffic.notObserved");
        return Dated(calls, traffic.CountedAt, traffic.Age, traffic.Stale);
    }

    /// <summary>
    /// A field as one row of the page: its name (and where it is sent, but in the body: a place Foundry has no word for, as
    /// the contract writes it), its type, its rules, and, once the operation was observed, the calls of recette traffic it
    /// appears in (« Vu dans le trafic », EP-001-S11). What the contract says of it follows its rules, but « Abandonné », beside its name.
    /// </summary>
    public static IReadOnlyList<Phrase> Field(CatalogueField field, OperationTrafficViewModel? traffic)
    {
        var place = Phrase.LabelOr("ui.operations.place." + field.Place, field.Place);
        var name = Phrase.Separated(Label("ui.operations.separator"), [field.Name, .. field.Place == "body" ? (Phrase[])[] : [place], .. Deprecated(field)]);
        Phrase[] row =
        [
            Line("ui.operations.field", name), Line("ui.operations.type", TypeText(field.Type)), Line("ui.operations.rule", RuleText(field)),
            .. field.Meaning?.Description is { } description ? [Line("ui.operations.meaning.description", SetBack(description))] : (Phrase[])[],
            .. ValuesText(field),
        ];
        return traffic is { Observed: true } observed ? [.. row, Line("ui.operations.traffic.column", SeenText(field, observed))] : row;
    }

    /// <summary>
    /// A response as one block (« Réponse · 201 »): what the contract says of it, what it carries (« Liste, chaque élément : objet »,
    /// « Aucun contenu »), then a line for each of its fields (« status · chaîne · requis · parmi pending, failed »).
    /// </summary>
    public static IReadOnlyList<Phrase> Answer(OperationAnswerViewModel answer) =>
    [
        Label("ui.operations.examples.response", answer.Status),
        .. answer.Description is { } description ? [description] : (Phrase[])[],
        ContentText(answer),
        .. answer.Fields.SelectMany(ShortField),
    ];

    /// <summary>A field of a request on one line, for a text to keep short: as one of a response, with where it is sent, but in the body, and whether a call has no argument for it.</summary>
    public static IReadOnlyList<Phrase> ShortField(DescribedInputViewModel input) => OnOneLine(input.Field,
    [
        .. input.Field.Place == "body" ? [] : (Phrase[])[Phrase.LabelOr("ui.operations.place." + input.Field.Place, input.Field.Place)],
        .. input.Typed ? [] : (Phrase[])[Label("agent.sheet.field.untyped")],
    ]);

    /// <summary>A field of a response or of a message on one line, whose place is that of the block that holds it.</summary>
    internal static Phrase[] ShortField(CatalogueField field) => OnOneLine(field, []);

    /// <summary>A field on one line, then what the contract says of it, set back so that it is read as no other field.</summary>
    private static Phrase[] OnOneLine(CatalogueField field, Phrase[] place) =>
    [
        Phrase.Separated(Label("ui.operations.separator"), [field.Name, .. place, .. Deprecated(field), TypeText(field.Type), RuleText(field), .. ValuesText(field)]),
        .. field.Meaning?.Description is { } description ? [Beneath(description)] : (Phrase[])[],
    ];

    /// <summary>A text of the contract under the line of what it describes, each of its lines set back so that none is read as a line of Foundry.</summary>
    internal static string Beneath(string text) => Inset + SetBack(text);

    /// <summary>A text of the contract, its next lines set back so that none is read as another field or another rule.</summary>
    private static string SetBack(string text) => text.ReplaceLineEndings("\n" + Inset);

    private static Phrase[] Deprecated(CatalogueField field) => field.Meaning is { Deprecated: true } ? [Label("ui.operations.meaning.deprecated")] : [];

    /// <summary>« Par défaut : EUR », « Exemple du contrat : USD »: the values the contract gives a field, never those of a reviewed example.</summary>
    private static Phrase[] ValuesText(CatalogueField field) =>
    [
        .. field.Meaning?.Default is { } preset ? [Label("ui.operations.meaning.default", SetBack(preset))] : (Phrase[])[],
        .. field.Meaning?.Example is { } example ? [Label("ui.operations.meaning.example", SetBack(example))] : (Phrase[])[],
    ];

    private static Phrase ContentText(OperationAnswerViewModel answer) => answer switch
    {
        { Readable: false } => Label("ui.operations.answers.unread"),
        { Type: null } => Label("ui.operations.answers.empty"),
        _ => Shape(answer.Type),
    };

    /// <summary>What a content is: « objet », or « Liste, chaque élément : objet ».</summary>
    internal static Phrase Shape(CatalogueFieldType type) =>
        type.Kind == "array" ? Label("ui.operations.answers.list", KindText(new CatalogueFieldType(type.Items, null, null, null))) : TypeText(type);

    /// <summary>
    /// The calls of the operation a field of its body appears in, out of all of them (« 1 102 sur 1 284 appels », « 0 sur
    /// 1 284 appels »); « non compté » for a field the counts do not cover (a parameter, a field of the items of an array).
    /// </summary>
    private static Phrase SeenText(CatalogueField field, OperationTrafficViewModel traffic)
    {
        var counted = field.Place == "body" ? traffic.Fields.FirstOrDefault(seen => seen.Name == field.Name) : null;
        return counted is null
            ? Label("ui.operations.traffic.notCounted")
            : Label(traffic.Calls == 1 ? "ui.operations.traffic.calls.one" : "ui.operations.traffic.calls.many",
                NumberText(Whole(counted.Calls)), NumberText(Whole(traffic.Calls)));
    }

    /// <summary>A count dated in UTC with its age (« … · comptes du 2026-12-09 08:30 UTC · vu il y a 2 h »), then « · ancienne » once stale.</summary>
    private static Phrase Dated(Phrase text, DateTimeOffset countedAt, TimeSpan age, bool stale)
    {
        var dated = Label("ui.operations.traffic.dated", text,
            Label("operation.context.utc", countedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)), AgeText(age));
        return stale ? Label("ui.operations.stale", dated) : dated;
    }

    /// <summary>An age as the page writes it: its two largest units from the first that is not zero (« 2 h 10 min », « 8 j »), « 0 min » under a minute.</summary>
    internal static Phrase AgeText(TimeSpan age)
    {
        var minutes = (long)age.TotalMinutes;
        (long Count, string Key)[] units = [(minutes / MinutesADay, "ui.catalogue.age.days"), (minutes % MinutesADay / 60, "ui.catalogue.age.hours"), (minutes % 60, "ui.catalogue.age.minutes")];
        var largest = Array.FindIndex(units, unit => unit.Count > 0);
        if (largest < 0)
        {
            return Label("ui.catalogue.age.minutes", "0");
        }

        return Phrase.Separated(" ", units.Skip(largest).Take(2).Where(unit => unit.Count > 0)
            .Select(unit => Label(unit.Key, unit.Count.ToString(CultureInfo.InvariantCulture))));
    }

    /// <summary>
    /// An example as the page writes it: its name, « nominal » or « erreur 422 », its technique, the provenance of its
    /// values by their kinds of origin, then « relu et livré » with who reviewed it and when, or « accepté par la règle
    /// automatique, non relu » with the day it was delivered.
    /// </summary>
    public static IReadOnlyList<Phrase> Example(OperationExampleViewModel example, bool reviewed) =>
    [
        example.Example,
        ExampleKindText(example),
        Label("ui.operations.examples.technique", Phrase.LabelOr("ui.technique." + example.Technique, example.Technique)),
        example.Origins.Count > 0
            ? Label("ui.operations.examples.provenance", Phrase.Separated(", ", example.Origins.Select(kind => Label("ui.origin.kind." + kind))))
            : Label("ui.operations.examples.noProvenance"),
        Label(reviewed ? "ui.operations.examples.reviewed" : "ui.operations.examples.automatic"),
        reviewed ? ReviewerText(example) : Label("ui.operations.examples.delivered", Day(example.DeliveredAt)),
    ];

    /// <summary>« Réponse · 201 », or « Réponse » when Foundry knows no status, as the page titles it.</summary>
    public static Phrase ResponseTitle(ExampleExchangeViewModel exchange) => exchange.Status is { } status
        ? Label("ui.operations.examples.response", status)
        : Label("ui.operations.examples.responseUnknown");

    /// <summary>The body of a request or of a response as written, « (vide) » when it has none.</summary>
    public static Phrase Body(string? body) => string.IsNullOrEmpty(body) ? Label("ui.operations.examples.emptyBody") : body;

    /// <summary>How many examples lost their content to the length of the answer, and where a person reads them.</summary>
    public static Phrase Cut(string key, int examples) =>
        Label(key + "." + (examples == 1 ? "one" : "many"), examples.ToString(CultureInfo.InvariantCulture));

    private static Phrase Line(string label, Phrase text) => Label("operation.context.line", Label(label), text);

    internal static Phrase OwnerText(ApiOwner owner)
    {
        if (owner.IsUnknown())
        {
            return Label("ui.catalogue.owner.unknown");
        }

        return owner.IsCommon() ? Label("ui.catalogue.owner.common") : string.Join(", ", owner.Teams.Select(team => team.Value));
    }

    /// <summary>Its kind (« tableau de chaînes » for an array of strings), then its unit (« entier en centimes »), then its format (« chaîne, date »).</summary>
    private static Phrase TypeText(CatalogueFieldType type)
    {
        var kind = KindText(type);
        var withUnit = type.Unit is { } unit ? Label("ui.operations.type.unit", kind, unit) : kind;
        return type.Format is { } format ? Label("ui.operations.type.format", withUnit, format) : withUnit;
    }

    private static Phrase KindText(CatalogueFieldType type)
    {
        if (type.Kind is not { } kind || !IsNamed(kind))
        {
            return Label("ui.operations.type.unknown");
        }

        if (kind != "array")
        {
            return Label("ui.operations.type." + kind);
        }

        return type.Items is { } items && IsNamed(items) ? Label("ui.operations.type.array." + items) : Label("ui.operations.type.array");
    }

    /// <summary>Required or optional first, then its values, its bounds, its length, its pattern and its number of items.</summary>
    private static Phrase RuleText(CatalogueField field)
    {
        var rules = field.Rules;
        Phrase[] all =
        [
            Label(field.Required ? "ui.operations.required" : "ui.operations.optional"),
            .. rules.Values.Count > 0 ? [Label("ui.operations.rule.values", string.Join(", ", rules.Values))] : (Phrase[])[],
            .. BoundsText(rules.Minimum, rules.Maximum),
            .. CountText("ui.operations.rule.length", rules.MinLength, rules.MaxLength),
            .. rules.Pattern is { } pattern ? [Label("ui.operations.rule.pattern", pattern)] : (Phrase[])[],
            .. CountText("ui.operations.rule.items", rules.MinItems, rules.MaxItems),
        ];
        return Phrase.Separated(Label("ui.operations.separator"), all);
    }

    private static Phrase[] BoundsText(CatalogueBound? minimum, CatalogueBound? maximum)
    {
        if (minimum is { Exclusive: false } least && maximum is { Exclusive: false } most)
        {
            return [Label("ui.operations.rule.between", NumberText(least.Value), NumberText(most.Value))];
        }

        return
        [
            .. minimum is { } lower ? [Label(lower.Exclusive ? "ui.operations.rule.above" : "ui.operations.rule.atLeast", NumberText(lower.Value))] : (Phrase[])[],
            .. maximum is { } upper ? [Label(upper.Exclusive ? "ui.operations.rule.below" : "ui.operations.rule.atMost", NumberText(upper.Value))] : (Phrase[])[],
        ];
    }

    /// <summary>A count the contract bounds (a length, a number of items): between, at least or at most.</summary>
    private static Phrase[] CountText(string key, int? least, int? most) => (least, most) switch
    {
        ({ } lower, { } upper) => [Label(key + ".between", Whole(lower), Whole(upper))],
        ({ } lower, null) => [Label(key + ".atLeast", Whole(lower))],
        (null, { } upper) => [Label(key + ".atMost", Whole(upper))],
        _ => [],
    };

    /// <summary>A count, grouped as the language groups it: « 40 000 ».</summary>
    internal static Phrase Count(int count) => NumberText(Whole(count));

    /// <summary>A number of the contract as the person reads it (« 99 999 999 », « 0,01 »); written otherwise (« 1e3 »), as the contract writes it.</summary>
    private static Phrase NumberText(string written)
    {
        var parts = Number.Match(written);
        if (!parts.Success)
        {
            return written;
        }

        var grouped = Phrase.Separated(Label("ui.operations.number.group"), Thousands.Split(parts.Groups[2].Value).Select(Phrase.Text));
        var decimals = parts.Groups[3].Value;
        return Phrase.Joined(parts.Groups[1].Value, grouped, decimals.Length > 0 ? Phrase.Joined(Label("ui.operations.number.decimal"), decimals) : string.Empty);
    }

    /// <summary>« nominal », « erreur 422 », or « erreur » when Foundry knows no status.</summary>
    private static Phrase ExampleKindText(OperationExampleViewModel example)
    {
        if (example.Kind == "nominal")
        {
            return Label("ui.operations.examples.nominal");
        }

        return example.Status is { } status ? Label("ui.operations.examples.error", status) : Label("ui.operations.examples.errorUnknown");
    }

    private static Phrase ReviewerText(OperationExampleViewModel example) => example.ReviewedAt is { } at
        ? Label("ui.operations.examples.reviewedBy", example.ReviewedBy ?? string.Empty, Day(at))
        : Label("ui.operations.examples.reviewedByUndated", example.ReviewedBy ?? string.Empty);

    /// <summary>The kinds of the contract the page names; any other one, or none, is « type non précisé ».</summary>
    private static bool IsNamed(string? kind) => kind is "string" or "integer" or "number" or "boolean" or "object" or "array";

    private static string Day(DateTimeOffset at) => at.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Whole(int count) => count.ToString(CultureInfo.InvariantCulture);
}
