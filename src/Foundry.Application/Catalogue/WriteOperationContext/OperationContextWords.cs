using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The words of the page of an operation in one language, written as the page writes them (webui
/// <c>operations.ts</c>): the type of a field in the person's words (« entier en centimes »), its rules (« requis · de 1 à
/// 99 999 999 »), a number grouped as the language groups it, the card of the API, the date of the last verification,
/// an example reviewed or accepted by the team's rule. Only the hours differ: the page writes the person's time, the
/// context UTC, said so.
/// </summary>
internal sealed partial class OperationContextWords(IOperationContextWording wording, Language language)
{
    /// <summary>The kinds of the contract the page names; any other one, or none, is « type non précisé ».</summary>
    private static readonly string[] Kinds = ["string", "integer", "number", "boolean", "object", "array"];

    [GeneratedRegex(@"^(-?)(\d+)(?:\.(\d+))?$")]
    private static partial Regex Number { get; }

    [GeneratedRegex(@"\B(?=(\d{3})+(?!\d))")]
    private static partial Regex Thousands { get; }

    public string Label(string key, params string[] parameters) => wording.Label(language, key, parameters);

    /// <summary>« payments-team · version 2.3.0 »: the owner as the catalogue names it, and the version in force.</summary>
    public string Card(ApiOwner owner, string version) => Label("ui.operations.card.line", OwnerText(owner), version);

    /// <summary>« vérifié le 2026-12-09 10:20 UTC », then « · ancienne » once stale.</summary>
    public string Verified(DateTimeOffset at, bool stale)
    {
        var verified = Label("ui.operations.verified", Label("operation.context.utc", at.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)));
        return stale ? Label("ui.operations.stale", verified) : verified;
    }

    /// <summary>
    /// A field as one row of the page: its name (and where it is sent, but in the body: a place Foundry has no word for, as
    /// the contract writes it), its type, its rules.
    /// </summary>
    public IReadOnlyList<string> Field(DescribedField field)
    {
        var place = wording.LabelOr(language, "ui.operations.place." + field.Place, field.Place);
        var name = field.Place == "body" ? field.Name : field.Name + Label("ui.operations.separator") + place;
        return [Line("ui.operations.field", name), Line("ui.operations.type", TypeText(field.Type)), Line("ui.operations.rule", RuleText(field))];
    }

    /// <summary>
    /// An example as the page writes it: its name, « nominal » or « erreur 422 », its technique, the provenance of its
    /// values by their kinds of origin, then « relu et livré » with who reviewed it and when, or « accepté par la règle
    /// automatique, non relu » with the day it was delivered.
    /// </summary>
    public IReadOnlyList<string> Example(OperationExampleViewModel example, bool reviewed) =>
    [
        example.Example,
        ExampleKindText(example),
        Label("ui.operations.examples.technique", wording.LabelOr(language, "ui.technique." + example.Technique, example.Technique)),
        example.Origins.Count > 0
            ? Label("ui.operations.examples.provenance", string.Join(", ", example.Origins.Select(kind => Label("ui.origin.kind." + kind))))
            : Label("ui.operations.examples.noProvenance"),
        Label(reviewed ? "ui.operations.examples.reviewed" : "ui.operations.examples.automatic"),
        reviewed ? ReviewerText(example) : Label("ui.operations.examples.delivered", Day(example.DeliveredAt)),
    ];

    private string Line(string label, string text) => Label("operation.context.line", Label(label), text);

    private string OwnerText(ApiOwner owner)
    {
        if (owner.IsUnknown())
        {
            return Label("ui.catalogue.owner.unknown");
        }

        return owner.IsCommon() ? Label("ui.catalogue.owner.common") : string.Join(", ", owner.Teams.Select(team => team.Value));
    }

    /// <summary>Its kind (« tableau de chaînes » for an array of strings), then its unit (« entier en centimes »), then its format (« chaîne, date »).</summary>
    private string TypeText(DescribedType type)
    {
        var kind = KindText(type);
        var withUnit = type.Unit is { } unit ? Label("ui.operations.type.unit", kind, unit) : kind;
        return type.Format is { } format ? Label("ui.operations.type.format", withUnit, format) : withUnit;
    }

    private string KindText(DescribedType type)
    {
        if (type.Kind is not { } kind || !Kinds.Contains(kind))
        {
            return Label("ui.operations.type.unknown");
        }

        if (kind != "array")
        {
            return Label("ui.operations.type." + kind);
        }

        return type.Items is { } items && Kinds.Contains(items) ? Label("ui.operations.type.array." + items) : Label("ui.operations.type.array");
    }

    /// <summary>Required or optional first, then its values, its bounds, its length, its pattern and its number of items.</summary>
    private string RuleText(DescribedField field)
    {
        var rules = field.Rules;
        string[] all =
        [
            Label(field.Required ? "ui.operations.required" : "ui.operations.optional"),
            .. rules.Values.Count > 0 ? [Label("ui.operations.rule.values", string.Join(", ", rules.Values))] : (string[])[],
            .. BoundsText(rules.Minimum, rules.Maximum),
            .. CountText("ui.operations.rule.length", rules.MinLength, rules.MaxLength),
            .. rules.Pattern is { } pattern ? [Label("ui.operations.rule.pattern", pattern)] : (string[])[],
            .. CountText("ui.operations.rule.items", rules.MinItems, rules.MaxItems),
        ];
        return string.Join(Label("ui.operations.separator"), all);
    }

    private string[] BoundsText(DescribedBound? minimum, DescribedBound? maximum)
    {
        if (minimum is { Exclusive: false } least && maximum is { Exclusive: false } most)
        {
            return [Label("ui.operations.rule.between", NumberText(least.Value), NumberText(most.Value))];
        }

        return
        [
            .. minimum is { } lower ? [Label(lower.Exclusive ? "ui.operations.rule.above" : "ui.operations.rule.atLeast", NumberText(lower.Value))] : (string[])[],
            .. maximum is { } upper ? [Label(upper.Exclusive ? "ui.operations.rule.below" : "ui.operations.rule.atMost", NumberText(upper.Value))] : (string[])[],
        ];
    }

    /// <summary>A count the contract bounds (a length, a number of items): between, at least or at most.</summary>
    private string[] CountText(string key, int? least, int? most) => (least, most) switch
    {
        ({ } lower, { } upper) => [Label(key + ".between", Whole(lower), Whole(upper))],
        ({ } lower, null) => [Label(key + ".atLeast", Whole(lower))],
        (null, { } upper) => [Label(key + ".atMost", Whole(upper))],
        _ => [],
    };

    /// <summary>A number of the contract as the person reads it (« 99 999 999 », « 0,01 »); written otherwise (« 1e3 »), as the contract writes it.</summary>
    private string NumberText(string written)
    {
        var parts = Number.Match(written);
        if (!parts.Success)
        {
            return written;
        }

        var grouped = Thousands.Replace(parts.Groups[2].Value, Label("ui.operations.number.group"));
        var decimals = parts.Groups[3].Value;
        return parts.Groups[1].Value + grouped + (decimals.Length > 0 ? Label("ui.operations.number.decimal") + decimals : string.Empty);
    }

    /// <summary>« nominal », « erreur 422 », or « erreur » when Foundry knows no status.</summary>
    private string ExampleKindText(OperationExampleViewModel example)
    {
        if (example.Kind == "nominal")
        {
            return Label("ui.operations.examples.nominal");
        }

        return example.Status is { } status ? Label("ui.operations.examples.error", status) : Label("ui.operations.examples.errorUnknown");
    }

    private string ReviewerText(OperationExampleViewModel example) => example.ReviewedAt is { } at
        ? Label("ui.operations.examples.reviewedBy", example.ReviewedBy ?? string.Empty, Day(at))
        : Label("ui.operations.examples.reviewedByUndated", example.ReviewedBy ?? string.Empty);

    private static string Day(DateTimeOffset at) => at.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Whole(int count) => count.ToString(CultureInfo.InvariantCulture);
}
