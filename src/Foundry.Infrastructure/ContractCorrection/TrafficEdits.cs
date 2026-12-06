using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Traffic;

namespace Foundry.Infrastructure.ContractCorrection;

/// <summary>
/// Where the edits that bring a contract in line with its traffic apply, and the text they write (E2.10, E2.13): found
/// from the operation, <c>paths</c> then its method, down to the schema of the request body or of the response of that
/// status, then property by property, following local <c>$ref</c> (<c>#/components/…</c>), at most <see cref="Hops"/> of
/// them and <see cref="Levels"/> levels. A value joins the end of an <c>enum</c> and a name leaves a <c>required</c>
/// list, written in block YAML or as a flow list on one line; a response is added after the operation's last; an
/// operation is added at the end of its path item, or with its path item at the end of <c>paths</c>. Anything else (an
/// alias, a flow collection on several lines, a JSON contract, a place not found, a response or an operation already
/// declared) is none: the edit is refused, the contract left as it is.
/// </summary>
internal sealed partial class TrafficEdits(MarkedMapping root, TextLines text)
{
    internal const int Hops = 16;
    internal const int Levels = 16;
    private const string Request = "request";
    private const string Links = "links";

    private static readonly HashSet<string> Reserved = ["true", "false", "null", "yes", "no", "on", "off", "y", "n", "~"];

    private readonly OrderedDictionary<string, PlannedLines> pathItems = [];
    private readonly HashSet<string> planned = [];
    private readonly OrderedDictionary<string, PlannedLines> responseLinks = [];

    /// <summary>The values at the end of the field's enumeration.</summary>
    public Planned? Enumeration(EnumExtension edit)
    {
        var values = edit.Values.Select(Yaml).OfType<string>().ToList();
        if (values.Count != edit.Values.Count)
        {
            return null;
        }
        return Field(edit.Field) is { } schema && Sequence(schema, "enum") is { } sequence ? Appended(sequence, values) : null;
    }

    /// <summary>The field's name out of its object's <c>required</c> list.</summary>
    public Planned? Release(RequiredRelease edit)
    {
        var names = edit.Field.Place.Trail.Names;
        if (names.Count == 0)
        {
            return null;
        }
        var name = names[^1];
        return Schema(edit.Field, [.. names.Take(names.Count - 1)]) is { } found && Required(found) is { } entry ? Released(entry, name) : null;
    }

    /// <summary>The response after the operation's last one, unless it is declared.</summary>
    public Insertion? Status(StatusDeclaration edit)
    {
        if (Operation(edit.Operation.Value) is not { } operation)
        {
            return null;
        }
        var declared = ResponsesNode(operation) is MarkedMapping responses
            && responses.Entries.Any(response => (YamlNodes.Scalar(response.Key) ?? string.Empty) == edit.Response.Status);
        return !declared && YamlNodes.Responses(operation) is { } entry ? YamlNodes.ResponseInsertion(entry, text, edit.Response) : null;
    }

    /// <summary>
    /// The link under the <c>links</c> of the operation's response of that status (E3.7): after the last link, with their
    /// indentation, when the response has them in block YAML, otherwise under a <c>links</c> key added after the
    /// response's last line, with the indentation of its keys; the links of one response under one key, however many
    /// (<see cref="ResponseLinks"/>). Never a name the response's links hold, nor one planned already, nor a response
    /// written as a <c>$ref</c>: its links would be those of the shared component, and a sibling of <c>$ref</c> is
    /// ignored.
    /// </summary>
    public bool Link(LinkAddition edit)
    {
        var response = edit.Site.Operation.Value + " " + edit.Site.Status;
        var found = Operation(edit.Site.Operation.Value) is { } operation
            && Block(ResponsesNode(operation)) is { } responses
            ? Tuple(responses, edit.Site.Status)
            : null;
        if (found is null || Block(found.Value) is not { Entries.Count: > 0 } body || Member(body, "$ref") is not null)
        {
            return false;
        }
        if (Place(found, edit) is not { } place || !planned.Add(response + " " + edit.Link.Heading.Name))
        {
            return false;
        }
        if (!responseLinks.TryGetValue(response, out var links))
        {
            links = new PlannedLines(place.After, [.. place.Header]);
            responseLinks[response] = links;
        }
        links.Lines.AddRange(Lines(edit, place.Column, place.Step));
        return true;
    }

    /// <summary>The new links, each response's after its line, under its <c>links</c> key when the response had none.</summary>
    public IReadOnlyList<Insertion> ResponseLinks() =>
        [.. responseLinks.Values.Select(links => new Insertion(links.After, [.. links.Lines]))];

    /// <summary>
    /// The operation at the end of its path item, or in a new path item at the end of <c>paths</c>, one per path however
    /// many operations it gets (<see cref="PathItems"/>); never one the contract declares, nor one planned already.
    /// </summary>
    public Planned? Operation(OperationAddition edit)
    {
        var operation = edit.Operation.Value.Split(' ', 2);
        if (operation.Length < 2 || !PathPattern().IsMatch(operation[1]))
        {
            return null;
        }
        var method = PlainText.LowerCaseRoot(operation[0]);
        var path = operation[1];
        if (Paths() is not { } paths || Block(paths.Value) is not { } items)
        {
            return null;
        }
        var indent = items.Entries[0].Key.Start.Column;
        var step = indent - paths.Key.Start.Column;
        var item = items.Entries.FirstOrDefault(tuple => path == (YamlNodes.Scalar(tuple.Key) ?? string.Empty));
        (int, int) place = (-1, planned.Count);
        if (item is not null)
        {
            if (!item.Written || Block(item.Value) is not { } methods
                || methods.Entries.Any(tuple => method == (YamlNodes.Scalar(tuple.Key) ?? string.Empty))
                || !planned.Add(edit.Operation.Value))
            {
                return null;
            }
            return YamlNodes.LastLine(methods.Entries[^1], text) is { } last && text.Holds(last)
                ? new Planned(place, [], [new Insertion(last, Lines(method, edit.Addition, indent + step, step))])
                : null;
        }
        if (YamlNodes.LastLine(items.Entries[^1], text) is not { } after || !text.Holds(after) || !planned.Add(edit.Operation.Value))
        {
            return null;
        }
        if (!pathItems.TryGetValue(path, out var created))
        {
            created = new PlannedLines(after, []);
            pathItems[path] = created;
        }
        created.Lines.AddRange(Lines(method, edit.Addition, indent + step, step));
        return new Planned(place, [], []);
    }

    /// <summary>The new path items, each after the last line of <c>paths</c> with all the operations planned under it, in the order of their first one.</summary>
    public IReadOnlyList<Insertion> PathItems()
    {
        if (Paths() is not { } paths || Block(paths.Value) is not { } items)
        {
            return [];
        }
        var indent = items.Entries[0].Key.Start.Column;
        return
        [
            .. pathItems.Select(item => new Insertion(
                item.Value.After,
                [new string(' ', indent) + item.Key + ":", .. item.Value.Lines])),
        ];
    }

    /// <summary>
    /// Whether this contract holds what the edit meant: the values in the enumeration, the name out of its
    /// <c>required</c> list, the response, the operation; an edit of the audit holds as its place is checked when planned.
    /// </summary>
    public bool Holds(IContractEdit edit) =>
        edit switch
        {
            EnumExtension extension => Field(extension.Field) is { } schema && Sequence(schema, "enum") is { } sequence
                && extension.Values.Select(Read).All(sequence.Items.Select(YamlNodes.Scalar).OfType<string>().ToList().Contains),
            RequiredRelease release => Released(release),
            StatusDeclaration declaration => Operation(declaration.Operation.Value) is { } operation
                && Block(ResponsesNode(operation)) is { } responses && Member(responses, declaration.Response.Status) is not null,
            OperationAddition addition => Operation(addition.Operation.Value) is not null,
            LinkAddition addition => HoldsLink(addition),
            _ => true,
        };

    /// <summary>A value given as JSON, written as YAML writes it: a plain word when it reads back the same, a double-quoted string otherwise; a number, a boolean or null as it is.</summary>
    internal static string? Yaml(string value)
    {
        var node = Json(value);
        if (node is not { } element || element.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
        {
            return null;
        }
        if (element.ValueKind != JsonValueKind.String)
        {
            return JsonText(element);
        }
        var text = element.GetString()!;
        return IsPlain(text) ? text : Quoted(text);
    }

    private bool HoldsLink(LinkAddition addition) =>
        Operation(addition.Site.Operation.Value) is { } operation
        && Block(ResponsesNode(operation)) is { } responses
        && Block(Member(responses, addition.Site.Status)) is { } response
        && Block(Member(response, Links)) is { } links
        && Member(links, addition.Link.Heading.Name) is not null;

    private bool Released(RequiredRelease edit)
    {
        var names = edit.Field.Place.Trail.Names;
        var name = names[^1];
        return Schema(edit.Field, [.. names.Take(names.Count - 1)]) is { } found
            && (Required(found) is not { } entry
                || !((MarkedSequence)entry.Value).Items.Any(node => name == YamlNodes.Scalar(node)));
    }

    private LinkPlace? Place(MarkedEntry response, LinkAddition edit)
    {
        var body = (MarkedMapping)response.Value;
        var indent = body.Entries[0].Key.Start.Column;
        var step = indent - response.Key.Start.Column;
        if (Tuple(body, Links) is { } links)
        {
            return Appended(links, edit);
        }
        return YamlNodes.LastLine(body.Entries[^1], text) is { } after && text.Holds(after)
            ? new LinkPlace(after, [new string(' ', indent) + Links + ":"], indent + step, step)
            : null;
    }

    /// <summary>After the response's last link, indented as its links are.</summary>
    private LinkPlace? Appended(MarkedEntry links, LinkAddition edit)
    {
        var key = links.Key.Start.Column;
        if (Block(links.Value) is not { Entries.Count: > 0 } named || Member(named, edit.Link.Heading.Name) is not null)
        {
            return null;
        }
        if (YamlNodes.LastLine(named.Entries[^1], text) is not { } after || !text.Holds(after))
        {
            return null;
        }
        var column = named.Entries[0].Key.Start.Column;
        return new LinkPlace(after, [], column, column - key);
    }

    /// <summary>The lines of one link: its name, the <c>operationId</c> it calls, its parameters and its description.</summary>
    private static List<string> Lines(LinkAddition edit, int indent, int step)
    {
        var at = new string(' ', indent + step);
        var lines = new List<string>
        {
            new string(' ', indent) + Scalar(edit.Link.Heading.Name) + ":",
            at + "operationId: " + Scalar(edit.Link.Call.Operation),
            at + "parameters:",
        };
        lines.AddRange(edit.Link.Call.Parameters.Select(pair => at + new string(' ', step) + Scalar(pair.Key) + ": " + Scalar(pair.Value)));
        lines.Add(at + "description: " + Scalar(edit.Link.Heading.Description));
        return lines;
    }

    /// <summary>A text written as YAML reads it back: a plain word, else a double-quoted string.</summary>
    private static string Scalar(string value) => IsPlain(value) ? value : Quoted(value);

    private static bool IsPlain(string value) => PlainWord().IsMatch(value) && !Reserved.Contains(PlainText.LowerCaseRoot(value));

    private static MarkedEntry? Tuple(MarkedMapping mapping, string key) =>
        mapping.Entries.FirstOrDefault(tuple => key == YamlNodes.Scalar(tuple.Key) && tuple.Written);

    private static List<string> Lines(string method, AddedOperation operation, int indent, int step)
    {
        var at = new string(' ', indent);
        var one = new string(' ', step);
        var lines = new List<string> { at + method + ":" };
        if (operation.Parameters.Count > 0)
        {
            lines.Add(at + one + "parameters:");
            foreach (var parameter in operation.Parameters)
            {
                lines.AddRange(
                [
                    at + one + one + "- name: " + parameter,
                    at + one + one + "  in: path",
                    at + one + one + "  required: true",
                    at + one + one + "  schema:",
                    at + one + one + "    type: string",
                ]);
            }
        }
        lines.Add(at + one + "responses:");
        lines.Add(at + one + one + "\"" + operation.Response.Status + "\":");
        lines.Add(at + one + one + one + "description: " + operation.Response.Description);
        return lines;
    }

    private MarkedEntry? Paths() =>
        YamlNodes.Entry(root, "paths") is { } paths && Block(paths.Value) is { Entries.Count: > 0 } ? paths : null;

    /// <summary>The operation the contract declares for <c>METHOD /path</c>, in block YAML.</summary>
    private MarkedMapping? Operation(string key)
    {
        var operation = key.Split(' ', 2);
        if (operation.Length < 2 || Paths() is not { } paths || Block(paths.Value) is not { } items)
        {
            return null;
        }
        return Block(Member(Block(Member(items, operation[1])), PlainText.LowerCaseRoot(operation[0])));
    }

    private static MarkedNode? ResponsesNode(MarkedMapping operation) => Member(operation, "responses");

    /// <summary>The schema of the field, from its operation down its names.</summary>
    private MarkedMapping? Field(DepartedField field) => Schema(field, field.Place.Trail.Names);

    private MarkedMapping? Schema(DepartedField field, ValueList<string> names)
    {
        if ("body" != field.Place.Trail.Location || names.Count > Levels)
        {
            return null;
        }
        var schema = Operation(field.Operation.Value) is { } operation ? Resolved(Body(operation, field.Place.Part)) : null;
        foreach (var name in names)
        {
            var properties = schema is null ? null : Block(Member(schema, "properties"));
            schema = properties is null ? null : Resolved(Member(properties, name));
        }
        return schema;
    }

    /// <summary>The schema of the request body, or of the response of that status.</summary>
    private static MarkedNode? Body(MarkedMapping operation, string part)
    {
        var owner = Request == part
            ? Member(operation, "requestBody")
            : Member(Block(ResponsesNode(operation)), part);
        var content = Block(Member(Block(owner), "content"));
        return Member(Block(JsonMedia(content)), "schema");
    }

    /// <summary>The JSON media type of a content: <c>application/json</c> first, else the first <c>+json</c>.</summary>
    private static MarkedNode? JsonMedia(MarkedMapping? content) =>
        content?.Entries
            .Where(tuple => tuple.Written)
            .Where(tuple => MediaType().IsMatch(PlainText.LowerCaseRoot(YamlNodes.Scalar(tuple.Key) ?? string.Empty)))
            .Select(tuple => tuple.Value)
            .FirstOrDefault();

    /// <summary>A schema with its local <c>$ref</c> followed, at most <see cref="Hops"/> of them.</summary>
    private MarkedMapping? Resolved(MarkedNode? schema)
    {
        var current = Block(schema);
        for (var hop = 0; hop <= Hops; hop++)
        {
            if (YamlNodes.Scalar(Member(current, "$ref")) is not { } reference)
            {
                return current;
            }
            current = Target(reference);
        }
        return null;
    }

    /// <summary>The node a local reference <c>#/components/schemas/Order</c> names.</summary>
    private MarkedMapping? Target(string reference)
    {
        if (!reference.StartsWith("#/", StringComparison.Ordinal))
        {
            return null;
        }
        MarkedMapping? node = root;
        foreach (var token in reference[2..].Split('/'))
        {
            var name = token.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
            node = Block(Member(node, name));
        }
        return node;
    }

    private static MarkedSequence? Sequence(MarkedMapping schema, string key) => Member(schema, key) as MarkedSequence;

    private Planned? Appended(MarkedSequence sequence, List<string> values)
    {
        (int, int) place = (sequence.Start.Line, sequence.Start.Column);
        if (sequence.Flow)
        {
            if (FlowLine(sequence) is not { } line)
            {
                return null;
            }
            var close = sequence.End.Column - 1;
            var before = TextLines.StripTrailing(line[..close]);
            var joined = string.Join(", ", values);
            var added = before.EndsWith('[') ? joined : ", " + joined;
            return new Planned(place, [new Replacement(sequence.Start.Line, before.Length, close, added)], []);
        }
        return LastItemPrefix(sequence) is { } prefix
            ? new Planned(place, [], [new Insertion(sequence.Items[^1].End.Line, [.. values.Select(value => prefix + value)])])
            : null;
    }

    private static MarkedEntry? Required(MarkedMapping found) =>
        found.Entries.FirstOrDefault(tuple => "required" == (YamlNodes.Scalar(tuple.Key) ?? string.Empty) && tuple.Written && tuple.Value is MarkedSequence);

    private Planned? Released(MarkedEntry entry, string name)
    {
        var sequence = (MarkedSequence)entry.Value;
        var items = sequence.Items;
        var found = items.FirstOrDefault(node => name == YamlNodes.Scalar(node));
        if (found is null)
        {
            return null;
        }
        (int, int) place = (found.Start.Line, found.Start.Column);
        if (sequence.Flow)
        {
            return ReleasedFromFlow(sequence, found, place);
        }
        var line = found.Start.Line;
        var alone = found.End.Line == line && text.Line(line) is { } written
            && ItemPrefix().IsMatch(written[..found.Start.Column]);
        if (!alone)
        {
            return null;
        }
        if (items.Count > 1)
        {
            return new Planned(place, [], [new Removal(line)]);
        }
        var key = entry.Key.End.Line;
        if (text.Line(key) is not { } keyLine || !TextLines.StripTrailing(keyLine).EndsWith(':'))
        {
            return null;
        }
        var length = TextLines.StripTrailing(keyLine).Length;
        return new Planned(place, [new Replacement(key, length, length, " []")], [new Removal(line)]);
    }

    private Planned? ReleasedFromFlow(MarkedSequence sequence, MarkedNode found, (int, int) place)
    {
        if (FlowLine(sequence) is not { } line)
        {
            return null;
        }
        var open = sequence.Start.Column;
        var close = sequence.End.Column;
        if (!FlowNames().IsMatch(line[open..close]))
        {
            return null;
        }
        var kept = sequence.Items.Where(node => node != found).Select(node => line[node.Start.Column..node.End.Column]);
        return new Planned(place, [new Replacement(sequence.Start.Line, open, close, "[" + string.Join(", ", kept) + "]")], []);
    }

    /// <summary>The line a flow collection is written on, when it starts and ends there.</summary>
    private string? FlowLine(MarkedSequence sequence) =>
        sequence.Start.Line == sequence.End.Line
        && text.Line(sequence.Start.Line) is { } line
        && sequence.End.Column > 0
        && sequence.End.Column <= line.Length
        && line[sequence.End.Column - 1] == ']'
            ? line
            : null;

    /// <summary>The text before the last item of a block sequence, <c>"      - "</c>, when it is alone on its line.</summary>
    private string? LastItemPrefix(MarkedSequence sequence)
    {
        if (sequence.Items.Count == 0 || sequence.Items[^1] is not MarkedScalar item || item.Start.Line != item.End.Line)
        {
            return null;
        }
        return text.Line(item.Start.Line) is { } line && item.Start.Column <= line.Length && ItemPrefix().IsMatch(line[..item.Start.Column])
            ? line[..item.Start.Column]
            : null;
    }

    private static MarkedNode? Member(MarkedMapping? mapping, string key) =>
        mapping?.Entries.FirstOrDefault(tuple => key == YamlNodes.Scalar(tuple.Key) && tuple.Written)?.Value;

    private static MarkedMapping? Block(MarkedNode? node) => node is MarkedMapping { Block: true } mapping ? mapping : null;

    /// <summary>A value given as JSON, as YAML reads it back: its text, or as JSON writes it.</summary>
    private static string Read(string value)
    {
        if (Json(value) is not { } node)
        {
            return value;
        }
        return node.ValueKind == JsonValueKind.String ? node.GetString()! : JsonText(node);
    }

    /// <summary>The first JSON value of a text, none when it holds none or is not JSON, as Jackson's <c>readTree</c> reads it.</summary>
    private static JsonElement? Json(string value)
    {
        try
        {
            var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(value));
            if (!reader.Read())
            {
                return null;
            }
            using var document = JsonDocument.ParseValue(ref reader);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>A JSON scalar as Jackson's <c>toString</c> writes it: a decimal number as its shortest round-trip text, a boolean, null.</summary>
    private static string JsonText(JsonElement node) =>
        node.ValueKind switch
        {
            JsonValueKind.Number => NumberText(node.GetRawText()),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Null => "null",
            _ => node.GetRawText(),
        };

    private static string NumberText(string raw) =>
        raw.AsSpan().IndexOfAny('.', 'e', 'E') < 0 || !double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            ? raw
            : number.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>A string as Jackson writes it between quotes: quote, backslash and control characters escaped, the rest as is.</summary>
    private static string Quoted(string value)
    {
        var quoted = new StringBuilder("\"");
        foreach (var character in value)
        {
            quoted.Append(character switch
            {
                '"' => "\\\"",
                '\\' => "\\\\",
                '\b' => "\\b",
                '\t' => "\\t",
                '\n' => "\\n",
                '\f' => "\\f",
                '\r' => "\\r",
                < ' ' => "\\u00" + ((int)character).ToString("X2", System.Globalization.CultureInfo.InvariantCulture),
                _ => character.ToString(),
            });
        }
        return quoted.Append('"').ToString();
    }

    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_.\\-]*\\z")]
    private static partial Regex PlainWord();

    [GeneratedRegex("^/[A-Za-z0-9/{}_.\\-~]*\\z")]
    private static partial Regex PathPattern();

    [GeneratedRegex("^\\[[ \\t\\n\\x0B\\f\\r]*[^\\[\\]{}#]*\\]\\z")]
    private static partial Regex FlowNames();

    [GeneratedRegex("^[ \\t\\n\\x0B\\f\\r]*-[ \\t\\n\\x0B\\f\\r]+\\z")]
    private static partial Regex ItemPrefix();

    [GeneratedRegex("^application/([a-z0-9.\\-]+\\+)?json(;[^\\n\\r\\u0085\\u2028\\u2029]*)?\\z")]
    private static partial Regex MediaType();

    /// <summary>Lines to add after a line, growing as planned: the operations of a new path item, the links of a response.</summary>
    private sealed record PlannedLines(int After, List<string> Lines);

    /// <summary>Where the links of a response go: after a line, under a <c>links</c> key to add or not, at a column, each level one step deeper.</summary>
    private sealed record LinkPlace(int After, IReadOnlyList<string> Header, int Column, int Step);
}

/// <summary>The changes of one edit at one place: replacements in lines, and whole lines.</summary>
internal sealed record Planned((int, int) Place, IReadOnlyList<Replacement> Replacements, IReadOnlyList<ILineChange> Lines)
{
    public bool Into(List<Replacement> allReplacements, List<ILineChange> allLines)
    {
        allReplacements.AddRange(Replacements);
        allLines.AddRange(Lines);
        return true;
    }
}
