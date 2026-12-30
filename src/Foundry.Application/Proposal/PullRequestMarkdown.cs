using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Writes the pull request text of a description in Markdown (E1.10, E1.20): the summary, the files, then the changes
/// grouped by severity, each breaking change linked to its review. What a producer named (paths, operations, item names)
/// is escaped, a mention (<c>@team</c>) included, and kept on one line, so it can neither open a link nor a heading.
/// Foundry's text keeps to GitHub's limits: a title or body too long for them is cut, and the body says so.
/// </summary>
public static partial class PullRequestMarkdown
{
    private const string Ellipsis = "…";

    /// <summary>
    /// The signs Markdown reads, but an underscore inside a word (<c>SOLD_OUT</c>, <c>order_id</c>): GitHub never reads
    /// it as emphasis, so it stays as the producer wrote it.
    /// </summary>
    [GeneratedRegex(@"[\\`*\[\]#<>!|~@]|(?<![\p{L}\p{N}])_|_(?![\p{L}\p{N}])")]
    private static partial Regex Markdown { get; }

    [GeneratedRegex("[^`]+")]
    private static partial Regex NotBackticks { get; }

    internal static PullRequestText Write(ProposalId proposal, PullRequestDescription.Described content, Language language,
        IPullRequestWording wording, ReviewPage reviewPage)
    {
        string api = content.Subject.Api.DisplayName();
        string files = string.Join("\n", content.FilePaths.Select(path => "- " + Code(path) + (path.EndsWith(".metadata.yaml", StringComparison.Ordinal) ? " " + Escaped(wording.Replacing(language)) : "")));
        string groups = string.Concat(content.Groups.Select(group => Group(proposal, group, language, wording, reviewPage)));

        string body = Escaped(wording.Summary(language, content.ItemCount, api)) + "\n\n## "
            + Escaped(wording.FilesHeading(language)) + "\n\n" + files + "\n" + groups;
        return new PullRequestText(FittedTitle(OneLine(wording.Title(language, api))), FittedBody(body, language, wording));
    }

    /// <summary>A title cut to GitHub's limit, its cut marked with an ellipsis.</summary>
    private static string FittedTitle(string title)
    {
        if (title.Length <= PullRequestTitle.Limit)
        {
            return title;
        }

        return Whole(title, PullRequestTitle.Limit - Ellipsis.Length) + Ellipsis;
    }

    /// <summary>A body cut after its last whole line that fits GitHub's limit, then a note that the review page shows every change.</summary>
    private static string FittedBody(string body, Language language, IPullRequestWording wording)
    {
        if (body.Length <= PullRequestBody.Limit)
        {
            return body;
        }

        string note = "\n\n" + Escaped(wording.Truncated(language)) + "\n";
        string kept = body[..(PullRequestBody.Limit - note.Length)];
        return kept[..kept.LastIndexOf('\n')] + note;
    }

    /// <summary>The first characters of a text, never splitting a character in two.</summary>
    private static string Whole(string text, int length)
    {
        if (char.IsHighSurrogate(text[length - 1]))
        {
            return text[..(length - 1)];
        }

        return text[..length];
    }

    private static string Group(ProposalId proposal, PullRequestDescription.SeverityGroup group, Language language,
        IPullRequestWording wording, ReviewPage reviewPage)
    {
        return "\n## " + Escaped(wording.GroupHeading(language, group.Severity, group.Changes.Count)) + "\n\n"
            + string.Join("\n", group.Changes.Select(change => "- " + Change(proposal, change, group.Severity, reviewPage)))
            + "\n";
    }

    /// <summary>A change as a line; a breaking change links to its review on the web page.</summary>
    private static string Change(ProposalId proposal, ReviewItemKey key, Severity severity, ReviewPage reviewPage)
    {
        string name = Escaped(key.Operation.Value) + " · " + Escaped(key.ItemName.Value);
        if (severity != Severity.Breaking)
        {
            return name;
        }

        return "[" + name + "](" + reviewPage.LinkTo(proposal, key) + ")";
    }

    /// <summary>Text a reader sees as written: Markdown signs escaped, on one line.</summary>
    internal static string Escaped(string text)
    {
        return Markdown.Replace(OneLine(text), sign => "\\" + sign.Value);
    }

    /// <summary>A code span that no backtick in the text can close early.</summary>
    internal static string Code(string text)
    {
        string line = OneLine(text);
        int longest = NotBackticks.Split(line).Max(piece => piece.Length);
        string fence = new('`', longest + 1);
        string padding = line.StartsWith('`') || line.EndsWith('`') ? " " : "";
        return fence + padding + line + padding + fence;
    }

    /// <summary>The text on one line: each line break, whatever its kind, a space.</summary>
    private static string OneLine(string text)
    {
        return text.ReplaceLineEndings(" ");
    }
}
