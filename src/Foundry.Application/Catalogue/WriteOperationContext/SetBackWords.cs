namespace Foundry.Application.Catalogue;

/// <summary>
/// How a part of a contract is written in a block an agent reads: on one line of names alone (« title · String! · jamais vide »), then under it, each announced
/// by its label and set back, what the contract says of it, so that no text of a contract is read as another part, nor as a word of Foundry on this line.
/// </summary>
internal static class SetBackWords
{
    private const string Inset = "  ";

    /// <summary>« Abandonné ».</summary>
    internal static Phrase Abandoned { get; } = ChannelWords.Label("ui.operations.meaning.deprecated");

    /// <summary>What stands on one line.</summary>
    internal static Phrase Dotted(params Phrase[] parts) => Phrase.Separated(ChannelWords.Label("ui.operations.separator"), parts);

    /// <summary>« Description : … »; nothing when the contract says nothing.</summary>
    internal static Phrase[] Described(string? description) =>
        description is null ? [] : [Beneath(ChannelWords.Line("ui.operations.meaning.description", SetBack(description)))];

    /// <summary>Texts of the contract under the line they complete, in this label.</summary>
    internal static Phrase Under(string label, params string[] texts) => Beneath(ChannelWords.Label(label, [.. texts.Select(text => Phrase.Text(SetBack(text)))]));

    internal static Phrase Beneath(Phrase line) => Phrase.Joined(Inset, line);

    internal static string OnOneLine(string text) => text.ReplaceLineEndings(" ");

    /// <summary>A text of the contract, its next lines set back further than any line of Foundry.</summary>
    private static string SetBack(string text) => text.ReplaceLineEndings("\n" + Inset + Inset);
}
