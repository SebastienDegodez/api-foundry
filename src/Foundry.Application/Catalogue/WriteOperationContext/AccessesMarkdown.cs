namespace Foundry.Application.Catalogue;

/// <summary>The accesses that open an operation in the Markdown an agent reads, at the internal portal and at the one of the partners alike.</summary>
internal static class AccessesMarkdown
{
    /// <summary>The accesses as a choice, that the contract asks for none, or, when they are not given, that they are not known yet.</summary>
    internal static void Write(OperationContextMarkdown context, Func<Phrase, string> say, IReadOnlyList<string>? accesses, bool optional)
    {
        context.Heading(2, say(Phrase.Label("ui.operations.access")));
        if (accesses is { Count: > 0 })
        {
            context.Contract([say(AccessWords.Choice(accesses, optional))]);
        }
        else
        {
            context.Paragraph(say(Phrase.Label(accesses is null ? "ui.operations.access.unknown" : "ui.operations.access.none")));
        }
    }
}
