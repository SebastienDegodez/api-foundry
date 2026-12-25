using System.Text;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The Markdown of the context of an operation as it is written, and that of an API and the index of the catalogue
/// (EP-002-S02), which write the same way: headings, paragraphs and lists of Foundry's words, and the texts
/// of the contract, each block announced by <c>announcement</c> (« Texte du contrat : ») and fenced
/// (<see cref="ContractTextBlock"/>). Blocks are separated by a blank line; the text ends with one line break.
/// </summary>
internal sealed class OperationContextMarkdown(string announcement)
{
    private readonly StringBuilder text = new();

    public void Heading(int level, string heading) => Paragraph(new string('#', level) + " " + heading);

    public void Paragraph(string paragraph) => text.Append(paragraph).Append("\n\n");

    /// <summary>Lines one under the other, as one block: the items of a list.</summary>
    public void Lines(IEnumerable<string> lines) => Paragraph(string.Join('\n', lines));

    /// <summary>One block of texts of the contract, announced.</summary>
    public void Contract(IReadOnlyList<string> lines)
    {
        Paragraph(announcement);
        Paragraph(ContractTextBlock.Of(lines));
    }

    /// <summary>One block, announced by <paramref name="title"/>, its fence announcing the language of its lines.</summary>
    public void Block(string title, IReadOnlyList<string> lines, string language)
    {
        Paragraph(title);
        Paragraph(ContractTextBlock.Of(lines, language));
    }

    /// <summary>A block for each list of texts of the contract, or the paragraph that says there is none.</summary>
    public void Contracts(IReadOnlyList<IReadOnlyList<string>> blocks, string none)
    {
        if (blocks.Count == 0)
        {
            Paragraph(none);
        }

        foreach (var lines in blocks)
        {
            Contract(lines);
        }
    }

    /// <summary>What <paramref name="part"/> holds, as it was written there.</summary>
    public void Add(OperationContextMarkdown part) => text.Append(part.text);

    /// <summary>How many characters it holds.</summary>
    public int Length() => text.Length;

    public string Text() => text.ToString().TrimEnd('\n') + "\n";
}
