namespace Foundry.Application.Catalogue;

/// <summary>What the Markdown of a GraphQL operation and that of a gRPC method write alike: the name that opens it, and a text of the contract, whole or its start.</summary>
internal static class AnswerParts
{
    /// <summary>The characters given of the name of a type named alone.</summary>
    private const int LongestName = 100;

    private const string Cut = "…";

    internal static OperationContextMarkdown Part(Func<Phrase, string> say) => new(say(Phrase.Label("operation.context.contract")));

    /// <summary>The operation by its name, then the address of the contract when it can be downloaded.</summary>
    internal static void WriteOperation(OperationContextMarkdown context, Func<Phrase, string> say, ApiOperationViewModel api, string operation)
    {
        context.Heading(2, say(Phrase.Label("operation.context.operation")));
        context.Contract([operation]);
        if (api.Downloadable)
        {
            context.Paragraph("[" + say(Phrase.Label("ui.api.contract.download")) + "](" + ContextAddress.OfContract(api.Api.Name) + ")");
        }
    }

    /// <summary>A text, announced by its title.</summary>
    internal static void WriteText(OperationContextMarkdown context, Func<Phrase, string> say, string title, string? text)
    {
        if (text is not null)
        {
            context.Paragraph(say(Phrase.Label(title)));
            context.Contract([text]);
        }
    }

    /// <summary>The first <paramref name="most"/> characters of a text, and <paramref name="note"/> when it is longer.</summary>
    internal static void WriteStart(OperationContextMarkdown context, Func<Phrase, string> say, string text, int most, string note)
    {
        context.Contract([StartOf(text, most)]);
        if (text.Length > most)
        {
            context.Paragraph(say(Phrase.Label(note)));
        }
    }

    /// <summary>The texts of a call, each announced by its title and whole, down to the first that would pass <paramref name="most"/> characters.</summary>
    internal static OperationContextMarkdown CallOf(Func<Phrase, string> say, IReadOnlyList<(string Title, string? Text)> texts, int most)
    {
        var context = Part(say);
        var fitting = Fitting(texts.Select(one => one.Text?.Length ?? 0), most);
        foreach (var (title, text) in texts.Take(fitting))
        {
            WriteText(context, say, title, text);
        }

        if (fitting < texts.Count)
        {
            context.Paragraph(say(Phrase.Label("operation.context.call.cut")));
        }

        return context;
    }

    /// <summary>How many of the first parts hold in <paramref name="most"/> characters, of which these are the lengths.</summary>
    internal static int Fitting(IEnumerable<int> lengths, int most)
    {
        var (count, characters) = (0, 0);
        foreach (var length in lengths)
        {
            characters += length;
            if (characters > most)
            {
                return count;
            }

            count++;
        }

        return count;
    }

    /// <summary>The start of a text, which says it was cut; the whole of a shorter one.</summary>
    internal static string StartOf(string text, int most) => text.Length > most ? text[..(char.IsHighSurrogate(text[most - 1]) ? most - 1 : most)] + Cut : text;

    /// <summary>The name of a type named alone.</summary>
    internal static string ShortName(string name) => StartOf(name, LongestName);
}
