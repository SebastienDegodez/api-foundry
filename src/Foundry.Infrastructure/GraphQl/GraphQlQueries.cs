using System.Text.Encodings.Web;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using GraphQLParser;
using GraphQLParser.AST;
using GraphQLParser.Exceptions;

namespace Foundry.Infrastructure.GraphQl;

/// <summary>
/// Reads a query observed in traffic with GraphQL-Parser (anti-corruption layer): the operation the client chose, its arguments as values
/// whether written, given by a variable or by its default, its named fragments in their place, without the fields a directive leaves out. A text
/// that is no query is not read; none is a failure. The text is hostile: what one query may unfold to is bounded.
/// </summary>
internal sealed class GraphQlQueries
{
    /// <summary>The characters of a query.</summary>
    internal const int Longest = 100_000;

    /// <summary>The characters a query unfolds to, a field, a fragment or a value counted as many: a fragment and a variable used again count again.</summary>
    private const int Unfolded = 1_000_000;
    private const int OfSelection = 1_000;
    private const int OfValue = 10;

    private static readonly AskedSelection Nothing = new([], []);

    private static readonly ParserOptions Options = new() { Ignore = IgnoreOptions.All };

    private readonly ILookup<string, GraphQLFragmentDefinition> fragments;
    private readonly ILookup<string, GraphQLValue?> defaults;
    private readonly SentValues values;
    private int left = Unfolded;
    private UnreadReason? unread;

    private GraphQlQueries(GraphQLDocument document, GraphQLOperationDefinition operation, SentValues values)
    {
        fragments = document.Definitions.OfType<GraphQLFragmentDefinition>().ToLookup(fragment => fragment.FragmentName.Name.StringValue, StringComparer.Ordinal);
        defaults = (operation.Variables?.Items ?? []).ToLookup(variable => variable.Variable.Name.StringValue, variable => variable.DefaultValue, StringComparer.Ordinal);
        this.values = values;
    }

    internal static AskedGraphQl? Asked(SentGraphQl sent) => Read(sent).Read;

    /// <summary>What a query asks, or why it is not read.</summary>
    internal static CallReading<AskedGraphQl> Read(SentGraphQl sent)
    {
        if (sent.Query.Length > Longest)
        {
            return UnreadReason.TooLarge;
        }

        try
        {
            var document = Parser.Parse(sent.Query, Options);
            return document.Definitions.OfType<GraphQLOperationDefinition>().Where(operation => sent.Values.Operation is not { } name || operation.Name?.StringValue == name).ToList() switch
            {
                [{ Operation: OperationType.Subscription }] => UnreadReason.Subscription,
                [var chosen] => new GraphQlQueries(document, chosen, sent.Values).Read(chosen),
                _ => UnreadReason.UnreadableQuery,
            };
        }
        catch (GraphQLParserException)
        {
            return UnreadReason.UnreadableQuery;
        }
    }

    private bool Exceeded => left < 0;

    private CallReading<AskedGraphQl> Read(GraphQLOperationDefinition operation)
    {
        var selection = Selection(operation.SelectionSet);
        return Exceeded ? unread ?? UnreadReason.TooLarge : new AskedGraphQl(operation.Operation.ToString(), selection);
    }

    private AskedSelection Selection(GraphQLSelectionSet? set)
    {
        var fields = new List<SelectedField>();
        var some = new List<AskedFragment>();
        foreach (var selected in (set?.Selections ?? []).Where(IsAsked).TakeWhile(_ => (left -= OfSelection) >= 0))
        {
            switch (selected)
            {
                case GraphQLField field:
                    fields.AddRange(Field(field));
                    break;
                case GraphQLInlineFragment fragment:
                    some.Add(new AskedFragment(fragment.TypeCondition?.Type.Name.StringValue, Selection(fragment.SelectionSet)));
                    break;
                case GraphQLFragmentSpread spread:
                    some.Add(Named(spread.FragmentName.Name.StringValue));
                    break;
            }
        }

        return new AskedSelection([.. fields], [.. some]);
    }

    /// <summary>None for an object whose every field a directive leaves out: nothing is asked of it.</summary>
    private IEnumerable<SelectedField> Field(GraphQLField field)
    {
        var name = field.Name.StringValue;
        var arguments = (field.Arguments?.Items ?? []).Select(argument => (Name: argument.Name.StringValue, Value: Json(argument.Value))).Where(argument => argument.Value is not null);
        var within = Selection(field.SelectionSet);
        return field.SelectionSet is not null && within == Nothing ? [] : [new SelectedField(
            new AnsweredField(field.Alias?.Name.StringValue ?? name, new CalledField(name, [.. arguments.Select(argument => new AskedArgument(argument.Name, new ExampleValue(argument.Value!)))])),
            within)];
    }

    /// <summary>The fragment of that name; the query is not read when it has none.</summary>
    private AskedFragment Named(string name)
    {
        var definition = fragments[name].FirstOrDefault();
        if (definition is null)
        {
            (left, unread) = (-1, UnreadReason.UnreadableQuery);
        }

        return new AskedFragment(definition?.TypeCondition.Type.Name.StringValue, Selection(definition?.SelectionSet));
    }

    /// <summary>Whether neither <c>@skip</c> nor <c>@include</c> leaves it out: as neither does a directive of another name.</summary>
    private bool IsAsked(ASTNode selected)
    {
        var directives = (selected as IHasDirectivesNode)?.Directives?.Items ?? [];
        left -= OfValue * directives.Count;
        return directives.TrueForAll(directive => directive.Name.StringValue switch { "skip" => !Holds(directive), "include" => Holds(directive), _ => true });
    }

    private bool Holds(GraphQLDirective directive) => (directive.Arguments?.Items ?? []).Exists(argument => Json(argument.Value) == "true");

    /// <summary>The value as JSON; none for a variable the client does not give and the query gives no default, and once the bound is passed.</summary>
    private string? Json(GraphQLValue? value)
    {
        if (Exceeded)
        {
            return null;
        }

        var json = value switch
        {
            null => null,
            GraphQLVariable variable => values.Variable(variable.Name.StringValue)?.Json ?? Json(defaults[variable.Name.StringValue].FirstOrDefault()),
            GraphQLListValue list => "[" + string.Join(',', (list.Values ?? []).Select(item => Json(item) ?? "null")) + "]",
            GraphQLObjectValue fields => "{" + string.Join(',', (fields.Fields ?? []).Select(field => (field.Name, Value: Json(field.Value)))
                .Where(field => field.Value is not null).Select(field => Quoted(field.Name.StringValue) + ":" + field.Value)) + "}",
            GraphQLEnumValue name => Quoted(name.Name.StringValue),
            GraphQLStringValue text => Quoted(text.Value.ToString()),
            IHasValueNode scalar => scalar.Value.ToString(),
            _ => "null",
        };
        left -= OfValue + (json?.Length ?? 0);
        return json;
    }

    private static string Quoted(string text) => "\"" + JavaScriptEncoder.UnsafeRelaxedJsonEscaping.Encode(text) + "\"";
}
