using System.Text.RegularExpressions;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The text of a memory file revised by a promotion (E4.2): the value added as one more list item, written like the last
/// item of the file (its indentation and its dash), every other line kept byte for byte and the file ending with a line
/// break of its own kind (<c>\r\n</c> when it has one); in a flow list without items below it (<c>customer.id: [CUS-1]</c>,
/// <c>[]</c>), on one line or several, the value added at the end of the list. A file created by a promotion is
/// <c>&lt;field&gt;:</c> then <c>  - &lt;value&gt;</c>.
/// </summary>
public sealed partial record MemoryText(string Value)
{
    private const string FirstItem = "  - ";

    /// <summary>The file a first promotion of this value creates.</summary>
    public static MemoryText Created(LearnedValue learned) =>
        new(learned.Field.Name + ":\n" + FirstItem + learned.Value.YamlItem() + "\n");

    /// <summary>This text with the value added as its last item.</summary>
    public MemoryText Adding(MemoryValue added) => InFlowList(added) ?? AsListItem(added);

    private MemoryText? InFlowList(MemoryValue added)
    {
        if (Item().IsMatch(Value))
        {
            return null;
        }

        var list = Flow().Match(Value);
        return list.Success ? Added(list.Groups[1].Index, Uncommented(list.Groups[1].Value), added) : null;
    }

    /// <summary>This text with the value written after these items of its flow list, which start at that place.</summary>
    private MemoryText Added(int start, string items, MemoryValue added)
    {
        var end = start + items.Length;
        return new MemoryText(Value[..end] + Separator(items) + added.YamlItem() + Value[end..]);
    }

    /// <summary>The items without the comments that end them, so that a value is never written inside a comment.</summary>
    private static string Uncommented(string items)
    {
        var trimmed = StripTrailing(items);
        var comment = LastComment().Match(trimmed);
        return comment.Success ? Uncommented(trimmed[..comment.Index]) : trimmed;
    }

    /// <summary>Nothing in an empty list, a space after a last comma, else a comma.</summary>
    private static string Separator(string items)
    {
        var listed = PlainText.Strip(items);
        if (listed.Length == 0)
        {
            return "";
        }

        return listed.EndsWith(',') ? " " : ", ";
    }

    private MemoryText AsListItem(MemoryValue added)
    {
        var ending = Value.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var body = Value.Length == 0 || Value.EndsWith('\n') ? Value : Value + ending;
        return new MemoryText(body + LastItemPrefix() + added.YamlItem() + ending);
    }

    private string LastItemPrefix() =>
        Item().Matches(Value).Select(found => found.Groups[1].Value).LastOrDefault() ?? FirstItem;

    /// <summary><c>String.stripTrailing</c>: without the trailing characters Java reads as white space.</summary>
    private static string StripTrailing(string text)
    {
        var end = text.Length;
        while (end > 0 && PlainText.IsSpace(text[end - 1]))
        {
            end--;
        }

        return text[..end];
    }

    [GeneratedRegex(@"^([ \t]*-[ \t]+)", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex Item();

    /// <summary>A flow list ending its line: its items, read without backtracking into them.</summary>
    [GeneratedRegex(@"^[^#\r\n]*:[ \t]*\[((?>[^\]]*))\][ \t]*(?=\r?$)", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex Flow();

    [GeneratedRegex(@"(?:^|[ \t])#[^\r\n]*\z", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex LastComment();
}
