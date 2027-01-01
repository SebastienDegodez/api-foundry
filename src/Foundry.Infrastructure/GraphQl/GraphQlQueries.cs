using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.OpenApi;
using GraphQLParser;
using GraphQLParser.AST;
using GraphQLParser.Exceptions;

namespace Foundry.Infrastructure.GraphQl;

/// <summary>
/// Reads the text of a query observed in traffic with GraphQL-Parser (anti-corruption layer): one operation that asks for one value, each
/// of its arguments given by a variable, and its fields by their names. Any other text is not read; none is a failure.
/// </summary>
internal static class GraphQlQueries
{
    private const string Introspection = "__";

    private static readonly ParserOptions Options = new() { Ignore = IgnoreOptions.All, MaxDepth = ReadingLimits.Depth };

    internal static AskedGraphQl? Asked(string query)
    {
        try
        {
            return Parser.Parse(query, Options).Definitions is [GraphQLOperationDefinition { Operation: not OperationType.Subscription, SelectionSet.Selections: [GraphQLField field] } operation]
                && (operation.Variables?.Items ?? []).TrueForAll(variable => variable.DefaultValue is null)
                && Arguments(field) is { } arguments && Fields(field.SelectionSet) is { } fields && IsPlain(field)
                    ? new AskedGraphQl(new AskedCall(OperationKey.OfGraphQl(field.Name.StringValue, operation.Operation == OperationType.Mutation), [.. arguments]), fields)
                    : null;
        }
        catch (Exception unreadable) when (unreadable is GraphQLParserException or GraphQLSyntaxErrorException or GraphQLMaxDepthExceededException)
        {
            return null;
        }
    }

    /// <summary>The arguments, each with its variable; none when one is written in the query, or given twice.</summary>
    private static List<AskedArgument>? Arguments(GraphQLField field)
    {
        var written = field.Arguments?.Items ?? [];
        return written.TrueForAll(argument => argument.Value is GraphQLVariable) && written.DistinctBy(argument => argument.Name.StringValue).Count() == written.Count
            ? [.. written.Select(argument => new AskedArgument(argument.Name.StringValue, ((GraphQLVariable)argument.Value).Name.StringValue))]
            : null;
    }

    /// <summary>The fields at that place and below; none when one is not a field of the schema asked by its name alone, or is asked twice.</summary>
    private static AskedFields? Fields(GraphQLSelectionSet? selection)
    {
        var fields = new List<AnswerField>();
        foreach (var selected in selection?.Selections ?? [])
        {
            if (selected is not GraphQLField { Arguments: null } field || !IsPlain(field) || field.Name.StringValue.StartsWith(Introspection, StringComparison.Ordinal) || Fields(field.SelectionSet) is not { } within)
            {
                return null;
            }

            fields.Add(new AnswerField(field.Name.StringValue, within));
        }

        return fields.DistinctBy(field => field.Name).Count() == fields.Count ? new AskedFields([.. fields]) : null;
    }

    private static bool IsPlain(GraphQLField field) => field is { Alias: null, Directives: null };
}
