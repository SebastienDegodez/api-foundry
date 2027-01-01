using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// A part of the text of a contract, as JSON: the API and the version in force, the lines <c>from</c> and <c>to</c> among <c>total</c>, the
/// lines <c>found</c> that contain the word asked, and the text.
/// </summary>
internal sealed record ContractTextView(string Api, string Version, int From, int To, int Total, IReadOnlyList<int> Found, string Text)
{
    public static ContractTextView Of(ContractTextViewModel read)
    {
        var (lines, text) = read.Excerpt.Part;
        return new(read.Api.Name.Value, read.Api.Version.Value, lines.Span.From, lines.Span.To, lines.Total, [.. read.Excerpt.Found], text);
    }
}
