namespace Foundry.Application.Catalogue;

/// <summary>The responses of an operation in the Markdown an agent reads, at the internal portal and at the one of the partners alike.</summary>
internal static class AnswersMarkdown
{
    /// <summary>A block for each response, or that the contract declares none.</summary>
    internal static void Write(OperationContextMarkdown context, Func<Phrase, string> say, IReadOnlyList<OperationAnswerViewModel> answers)
    {
        WriteTitle(context, say);
        context.Contracts([.. answers.Select(answer => (IReadOnlyList<string>)[.. OperationContextWords.Answer(answer).Select(say)])], say(Phrase.Label("ui.operations.answers.none")));
    }

    /// <summary>That the last pass kept nothing of them.</summary>
    internal static void WriteUnknown(OperationContextMarkdown context, Func<Phrase, string> say)
    {
        WriteTitle(context, say);
        context.Paragraph(say(Phrase.Label("ui.operations.answers.unknown")));
    }

    private static void WriteTitle(OperationContextMarkdown context, Func<Phrase, string> say) => context.Heading(2, say(Phrase.Label("ui.operations.answers")));
}
