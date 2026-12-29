using System.Globalization;

namespace Foundry.Api.Shared;

/// <summary>
/// The page a request asks of a list that grows without end (#1022): <c>page</c>, the first when absent, and <c>size</c>, its rows, never
/// more than <see cref="Most"/>. One way for every such list. A value that is not a page nor a size is refused as a
/// <see cref="MalformedRequestException"/> that names it.
/// </summary>
internal sealed record Paging(int Number, int Size)
{
    /// <summary>The rows of a page, unless the request asks fewer: the heaviest row, a comparison of versions, stays under 10,000 tokens a page.</summary>
    public const int Most = 30;

    public static ValueTask<Paging?> BindAsync(HttpContext context) =>
        ValueTask.FromResult<Paging?>(new Paging(Asked(context.Request, "page", 1, int.MaxValue), Asked(context.Request, "size", Most, Most)));

    /// <summary>The rows of the page, none past the last one, and what the page tells of the whole list.</summary>
    public (IReadOnlyList<TRow> Rows, PageView Page) Cut<TRow>(IReadOnlyList<TRow> rows)
    {
        var before = (long)(Number - 1) * Size;
        return (before < rows.Count ? [.. rows.Skip((int)before).Take(Size)] : [], new PageView(Number, Size, rows.Count));
    }

    /// <summary>The answer with the rows of the page alone in its list, and <c>page</c> beside its fields.</summary>
    public PagedAnswer<TAnswer> Of<TAnswer, TRow>(TAnswer answer, Func<TAnswer, IReadOnlyList<TRow>> list, Func<TAnswer, IReadOnlyList<TRow>, TAnswer> holding)
    {
        var (rows, page) = Cut(list(answer));
        return new(holding(answer, rows), page);
    }

    private static int Asked(HttpRequest request, string field, int unlessAsked, int most) => request.Query[field].ToString() switch
    {
        "" => unlessAsked,
        var text when int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var asked) && asked >= 1 && asked <= most => asked,
        _ => throw new MalformedRequestException(field),
    };
}

/// <summary>Where a page stands in its list, as JSON: its number, the rows it holds at most, and the rows of the whole list.</summary>
internal sealed record PageView(int Number, int Size, int Total);
