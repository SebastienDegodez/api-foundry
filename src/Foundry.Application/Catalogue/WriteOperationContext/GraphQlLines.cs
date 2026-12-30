using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Fields of a GraphQL schema written as one block, and the ways to shorten it, in their order: without what the schema says of them, then with the start
/// alone of their long lists, then without the last of them. Each says what it left out.
/// </summary>
internal sealed record GraphQlLines(IReadOnlyList<Phrase> Head, IReadOnlyList<GraphQlFieldViewModel> Fields, int LeftOut)
{
    /// <summary>The characters given of a long list, or of a long default value.</summary>
    internal const int StartOfAList = 500;

    private const string Cut = "…";

    /// <summary>What stands above the fields once their descriptions are left out.</summary>
    private IReadOnlyList<Phrase> BareHead { get; init; } = Head;

    /// <summary>What was shortened, said under the block.</summary>
    public IReadOnlyList<Phrase> Notes { get; private init; } = [];

    /// <summary>How a field is written, and whether what its type stands for is given elsewhere.</summary>
    public Func<GraphQlFieldViewModel, bool, IReadOnlyList<Phrase>> Written { get; private init; } = GraphQlOperationWords.Field;

    internal static GraphQlLines Of(GraphQlFieldsViewModel arguments) => new([], arguments.Shown, arguments.LeftOut);

    internal static GraphQlLines Of(GraphQlTypeViewModel type) =>
        new(GraphQlOperationWords.TypeHead(type), type.Fields.Shown, type.Fields.LeftOut) { BareHead = [GraphQlOperationWords.TypeName(type)] };

    internal static GraphQlLines OfResult(GraphQlFieldViewModel result) => new([], [result], 0) { Written = GraphQlOperationWords.Result };

    internal GraphQlLines WithoutDescriptions() => this with
    {
        Head = BareHead,
        Fields = [.. Fields.Select(Bare)],
        Notes = Head.Count > BareHead.Count || Fields.Any(IsDescribed) ? [Phrase.Label("graphql.context.descriptions.cut")] : [],
    };

    internal GraphQlLines WithShortLists() => this with
    {
        Fields = [.. Fields.Select(Short)],
        Notes = [.. Notes, .. Fields.Any(IsLong) ? (Phrase[])[Phrase.Label("graphql.context.lists.cut")] : []],
    };

    internal GraphQlLines First(int count) => this with { Fields = [.. Fields.Take(count)], LeftOut = LeftOut + Fields.Count - count };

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
        Default = field.Default is null ? null : StartOf(field.Default, StartOfAList),
    };

    /// <summary>The start of a text, which says it was cut; the whole of a shorter one.</summary>
    internal static string StartOf(string text, int most) => text.Length > most ? text[..(char.IsHighSurrogate(text[most - 1]) ? most - 1 : most)] + Cut : text;

    private static IReadOnlyList<T> Start<T>(IReadOnlyList<T> list, Func<T, string> text, T cut)
    {
        var kept = InStart(list, text);
        return kept < list.Count ? [.. list.Take(kept), cut] : list;
    }

    /// <summary>How many of the first texts of a list hold in its start.</summary>
    private static int InStart<T>(IReadOnlyList<T> list, Func<T, string> text)
    {
        var characters = 0;
        return list.TakeWhile(one => (characters += text(one).Length) <= StartOfAList).Count();
    }
}
