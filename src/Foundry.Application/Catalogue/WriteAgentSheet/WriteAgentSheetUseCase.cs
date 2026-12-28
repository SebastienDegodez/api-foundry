using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WriteAgentSheetQuery"/> (P5.4, NFR-P04): the sheet of a group of operations, written in Markdown for an agent that calls
/// them with <c>foundry call</c>: how a call goes, on the mock by default and outside it without writing unless the person allows
/// it, then, per operation, its command, the fields of its request, its responses and its errors, in the words of the page of
/// the operation (<see cref="OperationContextWords"/>). Each text that comes from the contract is in a block announced as such, which it cannot close
/// (<see cref="ContractTextBlock"/>): data to read, never an instruction. It names no address, and holds nothing of the person.
/// </summary>
public sealed class WriteAgentSheetUseCase(IOperationContextWording wording)
{
    /// <summary>How a call goes, one label per line.</summary>
    private static readonly string[] Rules = ["mock", "write", "values", "answer", "schema", "secret"];

    public string Handle(WriteAgentSheetQuery query)
    {
        string Say(Phrase phrase) => wording.Said(phrase, query.Language);
        var sheet = new OperationContextMarkdown(Say(Phrase.Label("operation.context.contract")));
        sheet.Heading(1, Say(Phrase.Label("agent.sheet.title")));
        sheet.Paragraph(Say(Phrase.Label("agent.sheet.preamble")));
        sheet.Contract([query.Api.Name.Value, Say(Phrase.Label("agent.sheet.version", query.Api.Version.Value)), .. query.Group is { } group ? [group] : (string[])[]]);
        sheet.Heading(2, Say(Phrase.Label("agent.sheet.rules")));
        sheet.Lines(Rules.Select(rule => "- " + Say(Phrase.Label("agent.sheet.rules." + rule))));
        foreach (var operation in query.Operations)
        {
            Write(sheet, Say, operation);
        }

        return sheet.Text();
    }

    private static void Write(OperationContextMarkdown sheet, Func<Phrase, string> say, TypedOperation typed)
    {
        var described = typed.Operation.Described;
        sheet.Heading(2, MarkdownInline.Of(typed.Operation.Operation.Text));
        sheet.Contract([described.Key.Value, .. described.Description is { } description ? [description] : (string[])[]]);
        sheet.Paragraph(say(Phrase.Label(described.Writes ? "agent.sheet.writes" : "agent.sheet.reads")));
        WriteCommand(sheet, say, typed.SafeCommand);
        sheet.Heading(3, say(Phrase.Label("ui.operations.fields.title")));
        if (described.Notices.Contains(DescriptionNotice.TextsUnknown))
        {
            sheet.Paragraph(say(Phrase.Label("ui.operations.meaning.unknown")));
        }

        sheet.Contracts(described.Inputs.Count == 0 ? [] : [Lines(say, [.. described.Inputs.SelectMany(input => OperationContextWords.ShortField(input))])], say(Phrase.Label("ui.operations.noField")));
        WriteAnswers(sheet, say, described.Outputs, "ui.operations.answers");
        WriteAnswers(sheet, say, described.Errors, "agent.sheet.errors");
    }

    private static void WriteCommand(OperationContextMarkdown sheet, Func<Phrase, string> say, string? command)
    {
        if (command is null)
        {
            sheet.Paragraph(say(Phrase.Label("agent.sheet.command.none")));
            return;
        }

        sheet.Block(say(Phrase.Label("agent.sheet.command")), [command], "sh");
    }

    /// <summary>A block for each response, that the contract declares none, or that Foundry does not know them.</summary>
    private static void WriteAnswers(OperationContextMarkdown sheet, Func<Phrase, string> say, IReadOnlyList<OperationAnswerViewModel>? answers, string title)
    {
        sheet.Heading(3, say(Phrase.Label(title)));
        sheet.Contracts(
            [.. (answers ?? []).Select(answer => Lines(say, OperationContextWords.Answer(answer)))],
            say(Phrase.Label(answers is null ? "agent.sheet.answers.unknown" : title + ".none")));
    }

    private static IReadOnlyList<string> Lines(Func<Phrase, string> say, IReadOnlyList<Phrase> lines) => [.. lines.Select(say)];
}
