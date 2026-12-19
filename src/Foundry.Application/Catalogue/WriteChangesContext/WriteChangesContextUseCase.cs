namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WriteChangesContextQuery"/> (FR-201, FR-301, FR-304, NFR-03, NFR-05): the « Changements » page of
/// an API written in Markdown for an agent, with the words of the page (<see cref="IOperationContextWording"/>,
/// <see cref="ChangesContextWords"/>): the name of the API, the date of its last verification (« ancienne » once stale),
/// then each comparison, the most recent first, « v2.4.1 → v3.0.0 », its pull request or its merge and when it was
/// compared; each operation, its consumers, the traffic samples its replay writes (counts only, EP-003-S04), and each
/// change with its classification; under each breaking change its migration guide as the owner team published it (the
/// explanation, the calls before and after, the example, « relu par … le … », « ancien » once stale) or « guide de
/// migration non publié ». It writes what the page holds and nothing else. Each text of a contract or of a team is in a
/// fenced block (<see cref="ContractTextBlock"/>); the hours are in UTC.
/// </summary>
public sealed class WriteChangesContextUseCase(IOperationContextWording wording)
{
    public string Handle(WriteChangesContextQuery query)
    {
        var page = query.Page;
        string Say(Phrase phrase) => wording.Said(phrase, query.Language);
        var context = new OperationContextMarkdown(Say(Phrase.Label("operation.context.contract")));
        context.Heading(1, Say(Phrase.Label("changes.context.title")));
        context.Paragraph(Say(Phrase.Label("changes.context.preamble")));
        context.Heading(2, Say(Phrase.Label("operation.context.api")));
        context.Contract([query.Api.Value]);
        if (page.VerifiedAt is { } verifiedAt)
        {
            context.Paragraph(Say(ChangesContextWords.Verified(verifiedAt, page.Stale)));
        }

        if (page.Comparisons.Count == 0)
        {
            context.Paragraph(Say(page.FirstVersion ? ChangesContextWords.FirstVersion(page.ImportedAt) : Phrase.Label("ui.changes.none")));
        }

        foreach (var comparison in page.Comparisons)
        {
            WriteComparison(context, Say, comparison);
        }

        return context.Text();
    }

    private static void WriteComparison(OperationContextMarkdown context, Func<Phrase, string> say, VersionComparisonViewModel comparison)
    {
        context.Heading(2, say(ChangesContextWords.Versions(comparison)));
        context.Paragraph(say(ChangesContextWords.State(comparison)));
        context.Paragraph(say(ChangesContextWords.Compared(comparison)));
        if (comparison.Unavailable)
        {
            context.Paragraph(say(Phrase.Label("ui.changes.unavailable")));
        }

        if (!comparison.Unavailable && comparison.Operations.Count == 0)
        {
            context.Paragraph(say(Phrase.Label("ui.changes.noChange")));
        }

        foreach (var operation in comparison.Operations)
        {
            context.Heading(3, say(Phrase.Label("ui.changes.operation")));
            context.Contract(operation.Key == operation.Operation ? [operation.Operation] : [operation.Operation, operation.Key]);
            Phrase consumers = operation.Consumers.Count > 0 ? MarkdownInline.Of(string.Join(", ", operation.Consumers)) : Phrase.Label("ui.changes.consumers.none");
            context.Paragraph(say(Phrase.Label("operation.context.line", Phrase.Label("ui.changes.consumers"), consumers)));
            if (operation.Samples is { } samples)
            {
                context.Paragraph(say(Phrase.Label("operation.context.line", Phrase.Label("ui.changes.samples"), ChangesContextWords.Samples(samples))));
            }

            foreach (var change in operation.Changes)
            {
                WriteChange(context, say, comparison, change);
            }
        }
    }

    private static void WriteChange(OperationContextMarkdown context, Func<Phrase, string> say, VersionComparisonViewModel comparison, ApiChangeViewModel change)
    {
        context.Contract([say(Phrase.Label("operation.context.line", Phrase.Label("ui.changes.change"), ChangesContextWords.Change(change)))]);
        context.Paragraph(say(Phrase.Label("operation.context.line", Phrase.Label("ui.changes.verdict"), ChangesContextWords.Verdict(change))));
        if (change.Guide is not { } guide)
        {
            return;
        }

        if (!guide.Published)
        {
            context.Paragraph(say(Phrase.Label("ui.migrationGuides.unpublished")));
            return;
        }

        context.Block(say(Phrase.Label("changes.context.guide")), [guide.Explanation ?? string.Empty], "text");
        if (guide.Calls is { } calls)
        {
            context.Block(say(Phrase.Label("changes.context.call", Phrase.Label("ui.migrationGuides.before", ChangesContextWords.Version(comparison.CurrentVersion)))), [calls.Before], "csharp");
            if (calls.After is { } after)
            {
                context.Block(say(Phrase.Label("changes.context.call", Phrase.Label("ui.migrationGuides.after", ChangesContextWords.Version(comparison.ProposedVersion)))), [after], "csharp");
            }
            else
            {
                context.Paragraph(say(Phrase.Label("ui.migrationGuides.removed", ChangesContextWords.Version(comparison.ProposedVersion))));
            }

            context.Paragraph(say(Phrase.Label("ui.migrationGuides.example", MarkdownInline.Of(calls.Example))));
        }

        context.Paragraph(say(ChangesContextWords.Reviewed(guide)));
    }
}
