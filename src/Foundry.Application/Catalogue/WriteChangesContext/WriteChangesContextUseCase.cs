using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WriteChangesContextQuery"/> (FR-201, FR-301, FR-304, NFR-03, NFR-05): the « Changements » page of
/// an API written in Markdown for an agent, with the words of the page (<see cref="IOperationContextWording"/>,
/// <see cref="ChangesContextWords"/>): the name of the API, the date of its last verification (« ancienne » once stale),
/// then each comparison, the most recent first, « v2.4.1 → v3.0.0 », its pull request or its merge and when it was
/// compared; each operation, its consumers, the traffic samples its replay writes (counts only, EP-003-S04), and each
/// change with its classification; under each breaking change its migration guide as the owner team published it (the
/// explanation, the calls before and after, the example, « relu par … le … », « ancien » once stale) or « guide de
/// migration non publié ». The calls of a guide hold the values of an example: they are left out, and it says so, when an agent
/// may not read each of them (NFR-02). A guide is given whole or not at all, and how many are not is said, so that the whole
/// stays under the length an agent reads (<see cref="AgentAnswerCap"/>); a change and its classification are never cut. Asked
/// since a version, it says up to which one, « Aucun changement depuis 3.0.0 » when nothing came into force since, whether changes may
/// be missing or the version in force went back, and the versions not in force yet by name alone, then each comparison written as on the whole page.
/// For an Events API, it says what Foundry compares of its contract, then the channels in place of the operations, and names what a
/// comparison did not compare; for a GraphQL API alike, the types its operations use beside them, each with those that lead to it.
/// For a gRPC service, its methods and the messages they use, and under each change what it does to the exchanges and to the code of a client;
/// the name of the next version, which is another service, is said, and that of another one its pull request touches and whose comparison is not shown.
/// It writes what the page holds and nothing else. Each text of a contract or of a team is in a
/// fenced block (<see cref="ContractTextBlock"/>) or escaped inline (<see cref="MarkdownInline"/>); the hours are in UTC.
/// </summary>
public sealed class WriteChangesContextUseCase(IOperationContextWording wording)
{
    public string Handle(WriteChangesContextQuery query)
    {
        string Say(Phrase phrase) => wording.Said(phrase, query.Language);
        IReadOnlyList<OperationContextMarkdown> guides =
        [
            .. query.Page.Comparisons.SelectMany(comparison => comparison.Operations.SelectMany(operation => operation.Changes)
                .Where(change => change.Guide is { Published: true }).Select(change => Guide(Say, comparison, change.Guide!))),
        ];
        var inFull = AgentAnswerCap.InFull(Written(Say, query, new(guides, 0)).Length(), [.. guides.Select(guide => guide.Length())]);
        return Written(Say, query, new(guides, inFull)).Text();
    }

    /// <summary>The whole document, the first <c>InFull</c> of the published guides written in full.</summary>
    private static OperationContextMarkdown Written(Func<Phrase, string> say, WriteChangesContextQuery query, PublishedGuides guides)
    {
        var page = query.Page;
        var context = Markdown(say);
        context.Heading(1, say(Phrase.Label("changes.context.title")));
        context.Paragraph(say(Phrase.Label(page.Since is null ? "changes.context.preamble" : "changes.context.since.preamble")));
        context.Heading(2, say(Phrase.Label("operation.context.api")));
        context.Contract([query.Api.Value]);
        if (page.VerifiedAt is { } verifiedAt)
        {
            context.Paragraph(say(ChangesContextWords.Verified(verifiedAt, page.Stale)));
        }

        foreach (var said in page.Since is { } since ? ChangesContextWords.Since(since, page.Comparisons.Count) : ChangesContextWords.Compared(page))
        {
            context.Paragraph(say(said));
        }

        if (page.Events)
        {
            context.Paragraph(say(EventChangeWords.Scope));
        }

        if (page.GraphQl)
        {
            context.Paragraph(say(GraphQlChangeWords.Scope));
        }

        if (page.Grpc)
        {
            context.Paragraph(say(GrpcChangeWords.Scope));
        }

        var inFull = new Queue<OperationContextMarkdown>(guides.Published.Take(guides.InFull));
        foreach (var comparison in page.Comparisons)
        {
            WriteComparison(context, say, comparison, inFull, page.Events || page.GraphQl || page.Grpc);
        }

        if (guides.Cut() is > 0 and var cut)
        {
            context.Paragraph(say(ChangesContextWords.Cut(cut, page.Since is not null)));
        }

        return context;
    }

    private static void WriteComparison(OperationContextMarkdown context, Func<Phrase, string> say, VersionComparisonViewModel comparison, Queue<OperationContextMarkdown> guides, bool inPart)
    {
        context.Heading(2, say(ChangesContextWords.Versions(comparison)));
        context.Paragraph(say(ChangesContextWords.State(comparison)));
        context.Paragraph(say(ChangesContextWords.Compared(comparison)));
        if (comparison.ProposedApi is { } service)
        {
            context.Paragraph(say(GrpcChangeWords.ProposedApi(comparison, service)));
        }

        if (comparison.LeftAside is { } other)
        {
            context.Paragraph(say(GrpcChangeWords.LeftAside(other)));
        }

        if (comparison.Unavailable)
        {
            context.Paragraph(say(Phrase.Label("ui.changes.unavailable")));
        }

        if (!comparison.Unavailable && comparison.Operations.Count == 0)
        {
            context.Paragraph(say(ChangesContextWords.NoChange(comparison, inPart)));
        }

        WriteNotCompared(context, say, comparison.NotCompared);
        foreach (var operation in comparison.Operations)
        {
            WriteOperation(context, say, operation);
            foreach (var change in operation.Changes)
            {
                WriteChange(context, say, change, guides);
            }
        }
    }

    /// <summary>What was not compared, never told as unchanged.</summary>
    private static void WriteNotCompared(OperationContextMarkdown context, Func<Phrase, string> say, UncomparedPlacesViewModel uncompared)
    {
        IReadOnlyList<string> places = [.. EventChangeWords.NotCompared(uncompared).Select(say)];
        if (places.Count > 0)
        {
            context.Paragraph(say(Phrase.Label("ui.changes.event.notCompared")));
            context.Contract(places);
        }
    }

    /// <summary>The operation and its consumers; one side of a channel by its address, its operation when it has one and its direction: nobody sees who listens to it, nor who calls a GraphQL API or a gRPC service.</summary>
    private static void WriteOperation(OperationContextMarkdown context, Func<Phrase, string> say, OperationChangesViewModel operation)
    {
        if (operation.Channel is { } channel)
        {
            context.Heading(3, say(Phrase.Label("ui.changes.event.channel")));
            context.Contract(operation.Key == operation.Operation ? [channel.Address] : [channel.Address, operation.Operation]);
            context.Paragraph(say(EventChangeWords.Direction(channel)));
            return;
        }

        if ((operation.GraphQl ?? operation.Grpc) is { } element)
        {
            context.Heading(3, say(operation.Grpc is null ? GraphQlChangeWords.Kind(element) : GrpcChangeWords.Kind(element)));
            context.Contract([element.Name, .. GraphQlChangeWords.UsedBy(element) is { } usedBy ? [say(usedBy)] : (string[])[]]);
            return;
        }

        context.Heading(3, say(Phrase.Label("ui.changes.operation")));
        context.Contract(operation.Key == operation.Operation ? [operation.Operation] : [operation.Operation, operation.Key]);
        Phrase consumers = operation.Consumers.Count > 0 ? MarkdownInline.Of(string.Join(", ", operation.Consumers)) : Phrase.Label("ui.changes.consumers.none");
        context.Paragraph(say(Phrase.Label("operation.context.line", Phrase.Label("ui.changes.consumers"), consumers)));
        if (operation.Samples is { } samples)
        {
            context.Paragraph(say(Phrase.Label("operation.context.line", Phrase.Label("ui.changes.samples"), ChangesContextWords.Samples(samples))));
        }
    }

    private static void WriteChange(OperationContextMarkdown context, Func<Phrase, string> say, ApiChangeViewModel change, Queue<OperationContextMarkdown> guides)
    {
        context.Contract([say(Phrase.Label("operation.context.line", Phrase.Label("ui.changes.change"), ChangesContextWords.Change(change)))]);
        context.Paragraph(say(Phrase.Label("operation.context.line", Phrase.Label("ui.changes.verdict"), ChangesContextWords.Verdict(change))));
        if (change.Effects is { } effects)
        {
            context.Paragraph(say(Phrase.Label("operation.context.line", Phrase.Label("ui.changes.grpc.effects"), GrpcChangeWords.Effects(effects))));
        }

        if (change.Guide is { Published: false })
        {
            context.Paragraph(say(Phrase.Label("ui.migrationGuides.unpublished")));
        }

        if (change.Guide is not { Published: true })
        {
            return;
        }

        if (guides.TryDequeue(out var guide))
        {
            context.Add(guide);
            return;
        }

        context.Paragraph(say(Phrase.Label("changes.context.guide.cut")));
    }

    /// <summary>A published guide whole: its explanation, its calls when an agent may read them, and its review.</summary>
    private static OperationContextMarkdown Guide(Func<Phrase, string> say, VersionComparisonViewModel comparison, ChangeGuideViewModel guide)
    {
        var context = Markdown(say);
        context.Block(say(Phrase.Label("changes.context.guide")), [guide.Explanation ?? string.Empty], "text");
        if (guide.Calls is { } calls)
        {
            WriteCalls(context, say, comparison, calls);
            context.Paragraph(say(Phrase.Label("ui.migrationGuides.example", MarkdownInline.Of(calls.Example))));
        }

        context.Paragraph(say(ChangesContextWords.Reviewed(guide)));
        return context;
    }

    private static void WriteCalls(OperationContextMarkdown context, Func<Phrase, string> say, VersionComparisonViewModel comparison, MigrationCallsViewModel calls)
    {
        if (!calls.ReadableByAgents)
        {
            context.Paragraph(say(Phrase.Label("changes.context.calls.withheld")));
        }

        if (calls.ReadableByAgents)
        {
            context.Block(say(Phrase.Label("changes.context.call", Phrase.Label("ui.migrationGuides.before", ChangesContextWords.Version(comparison.CurrentVersion)))), [calls.Before], "csharp");
        }

        if (calls is { ReadableByAgents: true, After: { } after })
        {
            context.Block(say(Phrase.Label("changes.context.call", Phrase.Label("ui.migrationGuides.after", ChangesContextWords.Version(comparison.ProposedVersion)))), [after], "csharp");
        }

        if (calls.After is null)
        {
            context.Paragraph(say(Phrase.Label("ui.migrationGuides.removed", ChangesContextWords.Version(comparison.ProposedVersion))));
        }
    }

    private static OperationContextMarkdown Markdown(Func<Phrase, string> say) => new(say(Phrase.Label("operation.context.contract")));

    /// <summary>The published guides, in the order of the changes, and how many of the first are written in full.</summary>
    private sealed record PublishedGuides(IReadOnlyList<OperationContextMarkdown> Published, int InFull)
    {
        public int Cut() => Published.Count - InFull;
    }
}
