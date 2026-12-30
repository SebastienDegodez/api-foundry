using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WriteOperationContextQuery"/> (FR-201, FR-206, NFR-02, NFR-03, NFR-05): the page of an operation
/// written in Markdown for an agent, in the order of the page and with its words (<see cref="IOperationContextWording"/>):
/// the card of the API, the date of its last verification (« ancienne » once stale), the address of its mock, except for an Events API, which has none, the operation,
/// the operations observed in the traffic counted, the fields of its request with their type and rules and, once the
/// operation was observed, the calls of recette traffic each appears in (EP-001-S11), the content of each of its responses, then its examples reviewed and delivered, each with its
/// request and its response when an agent may read their values and while the whole stays under the length an agent reads
/// (<see cref="AgentAnswerCap"/>), and, apart, those the team's rule accepted. The channel of an Events API takes the place of the request, the responses and the examples (<see cref="ChannelMarkdown"/>); that of a GraphQL API sends to its schema. It writes what the page holds and nothing else:
/// no other operation of the API, nothing read elsewhere. Each text that comes from the contract is in a block announced as such, which no text of the contract can
/// close (<see cref="ContractTextBlock"/>, Q3); the hours are written in UTC.
/// </summary>
public sealed class WriteOperationContextUseCase(IOperationContextWording wording)
{
    public string Handle(WriteOperationContextQuery query)
    {
        string Say(Phrase phrase) => wording.Said(phrase, query.Language);
        var exchanges = query.Channel is { } channel
            ? EventMockMarkdown.ReadableOf(Say, channel)
            : [.. (query.Page.Operation?.Examples.Reviewed ?? []).Where(IsReadable).Select(example => Exchange(Say, example.Exchange!))];
        var around = Written(Say, query, new(exchanges, 0));
        var inFull = AgentAnswerCap.InFull(around.Length(), [.. exchanges.Select(exchange => exchange.Length())]);
        return Written(Say, query, new(exchanges, inFull)).Text();
    }

    /// <summary>The whole page, the first <c>InFull</c> of the exchanges an agent may read written in full.</summary>
    private static OperationContextMarkdown Written(Func<Phrase, string> say, WriteOperationContextQuery query, ReadableExchanges exchanges)
    {
        var page = query.Page;
        var context = new OperationContextMarkdown(say(Phrase.Label("operation.context.contract")));
        context.Heading(1, say(Phrase.Label("operation.context.title")));
        context.Paragraph(say(Phrase.Label("operation.context.preamble")));
        context.Heading(2, say(Phrase.Label("operation.context.api")));
        context.Contract([page.Api.Name.Value, say(OperationContextWords.Card(page.Owner, page.Api.Version.Value))]);
        if (page.VerifiedAt is { } verifiedAt)
        {
            context.Paragraph(say(OperationContextWords.Verified(verifiedAt, page.Stale)));
        }

        if (page.Traffic is { } traffic)
        {
            context.Paragraph(say(OperationContextWords.ApiTraffic(traffic)));
        }

        if (!page.ServesEvents())
        {
            context.Heading(2, say(Phrase.Label("ui.operations.mock")));
            IReadOnlyList<IReadOnlyList<string>> mock = page.MockAddress is { } address ? [[address]] : [];
            context.Contracts(mock, say(Phrase.Label("ui.operations.noMock")));
        }

        if (page.MockAddress is not null && page.Operation is { Security.Count: > 0 })
        {
            context.Paragraph(say(Phrase.Label("ui.operations.access.mock")));
        }

        if (query.Channel is { } channel)
        {
            ChannelMarkdown.Write(context, say, channel, exchanges);
        }
        else if (page is { Operation: { } asked } && page.ServesGraphQl())
        {
            WriteGraphQl(context, say, page, asked);
        }
        else if (page.Operation is { } operation)
        {
            WriteOperation(context, say, operation, exchanges);
        }

        return context;
    }

    /// <summary>An operation of a GraphQL API by its name, and that its schema, to download when Microcks holds it, says what it takes and gives: never that it has no field.</summary>
    private static void WriteGraphQl(OperationContextMarkdown context, Func<Phrase, string> say, ApiOperationViewModel page, OperationPageViewModel operation)
    {
        context.Heading(2, say(Phrase.Label("operation.context.operation")));
        context.Contract([operation.Operation]);
        context.Paragraph(say(Phrase.Label("operation.context.graphql")));
        if (page.Downloadable)
        {
            context.Paragraph("[" + say(Phrase.Label("ui.api.contract.download")) + "](" + ContextAddress.OfContract(page.Api.Name) + ")");
        }
    }

    /// <summary>The operation (its name, its key when it differs, its group), its fields, then its examples.</summary>
    private static void WriteOperation(OperationContextMarkdown context, Func<Phrase, string> say, OperationPageViewModel operation, ReadableExchanges exchanges)
    {
        context.Heading(2, say(Phrase.Label("operation.context.operation")));
        List<string> named = [operation.Operation];
        if (operation.Key != operation.Operation)
        {
            named.Add(operation.Key);
        }

        if (operation.Group is { } group)
        {
            named.Add(group);
        }

        context.Contract(named);
        if (operation.Description is { } description)
        {
            context.Paragraph(say(Phrase.Label("operation.context.description")));
            context.Contract([description]);
        }

        if (operation.Security is not null || operation.Responses is not null)
        {
            AccessesMarkdown.Write(context, say, operation.Security, operation.SecurityOptional);
        }

        context.Heading(2, say(Phrase.Label("operation.context.fields")));
        if (operation.Traffic is { } traffic)
        {
            context.Paragraph(say(OperationContextWords.OperationTraffic(traffic)));
        }

        if (operation.AwaitsMeanings)
        {
            context.Paragraph(say(Phrase.Label("ui.operations.meaning.unknown")));
        }

        context.Contracts([.. operation.Fields.Select(field => SaidLines(say, OperationContextWords.Field(field, operation.Traffic)))], say(Phrase.Label("ui.operations.noField")));
        if (operation.Answers is { } answers)
        {
            AnswersMarkdown.Write(context, say, answers);
        }
        else if (operation.Responses is not null)
        {
            AnswersMarkdown.WriteUnknown(context, say);
        }

        context.Heading(2, say(Phrase.Label("ui.operations.examples")));
        WriteReviewed(context, say, operation.Examples.Reviewed, exchanges);
        if (operation.Examples.Automatic.Count > 0)
        {
            context.Heading(3, say(Phrase.Label("ui.operations.examples.automaticTitle")));
            foreach (var example in operation.Examples.Automatic)
            {
                context.Contract(SaidLines(say, OperationContextWords.Example(example, reviewed: false)));
            }
        }
    }

    /// <summary>
    /// The examples a person reviewed, each by its name and its facts, then its request and its response: that they are left
    /// out when an agent may not read each of their values (NFR-02), nothing when the last pass kept none or when they no
    /// longer fit; how many no longer fit is said once, after the last example.
    /// </summary>
    private static void WriteReviewed(OperationContextMarkdown context, Func<Phrase, string> say, IReadOnlyList<OperationExampleViewModel> reviewed, ReadableExchanges exchanges)
    {
        if (reviewed.Count == 0)
        {
            context.Paragraph(say(Phrase.Label("ui.operations.examples.none")));
        }

        var inFull = new Queue<OperationContextMarkdown>(exchanges.Readable.Take(exchanges.InFull));
        foreach (var example in reviewed)
        {
            context.Contract(SaidLines(say, OperationContextWords.Example(example, reviewed: true)));
            if (example is { Exchange: not null, ReadableByAgents: false })
            {
                context.Paragraph(say(Phrase.Label("operation.context.example.withheld")));
            }

            if (IsReadable(example) && inFull.TryDequeue(out var exchange))
            {
                context.Add(exchange);
            }
        }

        if (exchanges.Cut() is > 0 and var cut)
        {
            context.Paragraph(say(OperationContextWords.Cut("operation.context.example.cut", cut)));
        }
    }

    private static bool IsReadable(OperationExampleViewModel example) => example is { Exchange: not null, ReadableByAgents: true };

    /// <summary>The request and the response of a reviewed example, as the page shows them.</summary>
    private static OperationContextMarkdown Exchange(Func<Phrase, string> say, ExampleExchangeViewModel exchange)
    {
        var context = new OperationContextMarkdown(say(Phrase.Label("operation.context.contract")));
        context.Paragraph(say(Phrase.Label("ui.operations.examples.request")));
        context.Contract([say(OperationContextWords.Body(exchange.Request))]);
        context.Paragraph(say(OperationContextWords.ResponseTitle(exchange)));
        context.Contract([say(OperationContextWords.Body(exchange.Response))]);
        return context;
    }

    private static IReadOnlyList<string> SaidLines(Func<Phrase, string> say, IReadOnlyList<Phrase> lines) => [.. lines.Select(say)];
}
