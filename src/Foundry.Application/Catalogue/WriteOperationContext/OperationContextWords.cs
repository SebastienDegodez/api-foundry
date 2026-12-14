using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The words of the page of an operation, chosen as the page chooses them (webui <c>operations.ts</c>) and not yet said in
/// a language (<see cref="Phrase"/>): the type of a field in the person's words (« entier en centimes »), its rules
/// (« requis · de 1 à 99 999 999 »), a number grouped as the language groups it, the card of the API, the date of the
/// last verification, an example reviewed or accepted by the team's rule. Only the hours differ: the page writes the
/// person's time, the context UTC, said so.
/// </summary>
internal static partial class OperationContextWords
{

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
    /// A field as one row of the page: its name (and where it is sent, but in the body: a place Foundry has no word for, as
    /// the contract writes it), its type, its rules.
    /// </summary>
    public static IReadOnlyList<Phrase> Field(DescribedField field)
    {
        var place = Phrase.LabelOr("ui.operations.place." + field.Place, field.Place);
        var name = field.Place == "body" ? field.Name : Phrase.Joined(field.Name, Label("ui.operations.separator"), place);
        return [Line("ui.operations.field", name), Line("ui.operations.type", TypeText(field.Type)), Line("ui.operations.rule", RuleText(field))];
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

    private static Phrase Line(string label, Phrase text) => Label("operation.context.line", Label(label), text);

    private static Phrase OwnerText(ApiOwner owner)
    {
        if (owner.IsUnknown())
        {
            return Label("ui.catalogue.owner.unknown");
        }

        return owner.IsCommon() ? Label("ui.catalogue.owner.common") : string.Join(", ", owner.Teams.Select(team => team.Value));
    }

    /// <summary>Its kind (« tableau de chaînes » for an array of strings), then its unit (« entier en centimes »), then its format (« chaîne, date »).</summary>
    private static Phrase TypeText(DescribedType type)
    {
        var kind = KindText(type);
        var withUnit = type.Unit is { } unit ? Label("ui.operations.type.unit", kind, unit) : kind;
        return type.Format is { } format ? Label("ui.operations.type.format", withUnit, format) : withUnit;
    }

    private static Phrase KindText(DescribedType type)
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
    private static Phrase RuleText(DescribedField field)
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

    private static Phrase[] BoundsText(DescribedBound? minimum, DescribedBound? maximum)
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
