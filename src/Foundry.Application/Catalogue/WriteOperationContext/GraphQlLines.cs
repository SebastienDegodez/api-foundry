using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>Fields of a GraphQL schema written as one block, and the ways to shorten it (<see cref="ICutLines"/>).</summary>
internal sealed record GraphQlLines(IReadOnlyList<Phrase> Head, IReadOnlyList<GraphQlFieldViewModel> Fields, int LeftOut) : ICutLines
{
    /// <summary>The characters given of a long list, or of a long default value.</summary>
    internal const int StartOfAList = 500;

    private const string Cut = "…";

    /// <summary>What stands above the fields once their descriptions are left out.</summary>
    private IReadOnlyList<Phrase> BareHead { get; init; } = Head;

    /// <summary>What was shortened.</summary>
    private IReadOnlyList<Phrase> Shortenings { get; init; } = [];

    public int Count => Fields.Count;

    public IEnumerable<string> Describes => Fields.Where(StandsForSeveral).Select(NameOf);

    public IReadOnlyList<Phrase> Notes => [.. Shortenings, .. LeftOut > 0 ? (Phrase[])[Phrase.Label("ui.graphql.leftOut", OperationContextWords.Count(LeftOut))] : []];

    /// <summary>How a field is written, and whether what its type stands for is given elsewhere.</summary>
    private Func<GraphQlFieldViewModel, bool, IReadOnlyList<Phrase>> FieldWords { get; init; } = GraphQlOperationWords.Field;

    internal static GraphQlLines Of(GraphQlFieldsViewModel arguments) => new([], arguments.Shown, arguments.LeftOut);

    internal static GraphQlLines Of(GraphQlTypeViewModel type) =>
        new(GraphQlOperationWords.TypeHead(type), type.Fields.Shown, type.Fields.LeftOut) { BareHead = [GraphQlOperationWords.TypeName(type)] };

    internal static GraphQlLines OfResult(GraphQlFieldViewModel result) => new([], [result], 0) { FieldWords = GraphQlOperationWords.Result };

    public ICutLines WithoutDescriptions() => this with
    {
        Head = BareHead,
        Fields = [.. Fields.Select(Bare)],
        Shortenings = Head.Count > BareHead.Count || Fields.Any(IsDescribed) ? [Phrase.Label("graphql.context.descriptions.cut")] : [],
    };

    public ICutLines WithShortLists() => this with
    {
        Fields = [.. Fields.Select(Short)],
        Shortenings = [.. Shortenings, .. Fields.Any(IsLong) ? (Phrase[])[Phrase.Label("graphql.context.lists.cut")] : []],
    };

    public ICutLines First(int count) => this with { Fields = [.. Fields.Take(count)], LeftOut = LeftOut + Fields.Count - count };

    public IReadOnlyList<Phrase> Written(IReadOnlySet<string> described)
    {
        var known = new HashSet<string>(described, StringComparer.Ordinal);
        return [.. Head, .. Fields.SelectMany(field => FieldWords(field, StandsForSeveral(field) && !known.Add(NameOf(field))))];
    }

    private static bool StandsForSeveral(GraphQlFieldViewModel field) => field.Values.Count + field.OneOf.Count > 0;

    private static string NameOf(GraphQlFieldViewModel field) => new GraphQlTypeReference(field.Type).Named();

    private static bool IsDescribed(GraphQlFieldViewModel field) =>
        field.Description is not null || field.Deprecation is { Length: > 0 } || field.TypeDescription is not null || field.Values.Any(value => value.Description is not null);

    private static GraphQlFieldViewModel Bare(GraphQlFieldViewModel field) => field with
    {
        Description = null,
        Deprecation = field.Deprecation is null ? null : string.Empty,
        TypeDescription = null,
        Values = [.. field.Values.Select(value => value with { Description = null })],
    };

    private static bool IsLong(GraphQlFieldViewModel field) =>
        InStart(field.Values, value => value.Value) < field.Values.Count || InStart(field.OneOf, name => name) < field.OneOf.Count
        || InStart(field.Arguments, argument => argument) < field.Arguments.Count || field.Default?.Length > StartOfAList;

    private static GraphQlFieldViewModel Short(GraphQlFieldViewModel field) => field with
    {
        Values = Start(field.Values, value => value.Value, new(Cut, null, false)),
        OneOf = Start(field.OneOf, name => name, Cut),
        Arguments = Start(field.Arguments, argument => argument, Cut),
        Default = field.Default is null ? null : AnswerParts.StartOf(field.Default, StartOfAList),
    };

    private static IReadOnlyList<T> Start<T>(IReadOnlyList<T> list, Func<T, string> text, T cut)
    {
        var kept = InStart(list, text);
        return kept < list.Count ? [.. list.Take(kept), cut] : list;
    }

    /// <summary>How many of the first texts of a list hold in its start.</summary>
    private static int InStart<T>(IReadOnlyList<T> list, Func<T, string> text) => AnswerParts.Fitting(list.Select(one => text(one).Length), StartOfAList);
}
