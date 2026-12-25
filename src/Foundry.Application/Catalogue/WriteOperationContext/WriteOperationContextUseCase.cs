using Foundry.Application.ContractAudits;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WriteOperationContextQuery"/> (FR-201, FR-206, NFR-02, NFR-03, NFR-05): the page of an operation
/// written in Markdown for an agent, in the order of the page and with its words (<see cref="IOperationContextWording"/>):
/// the card of the API, the date of its last verification (« ancienne » once stale), the address of its mock, the operation,
/// the operations observed in the traffic counted, the fields of its request with their type and rules and, once the
/// operation was observed, the calls of recette traffic each appears in (EP-001-S11), then its examples reviewed and delivered, each with its
/// request and its response when an agent may read their values, and, apart, those the team's rule accepted. It writes what the page holds and nothing else: no other operation of the API, nothing read
/// elsewhere. Each text that comes from the contract is in a block announced as such, which no text of the contract can
/// close (<see cref="ContractTextBlock"/>, Q3); the hours are written in UTC.
/// </summary>
public sealed class WriteOperationContextUseCase(IOperationContextWording wording)
{
    public string Handle(WriteOperationContextQuery query)
    {
        var page = query.Page;
        string Say(Phrase phrase) => wording.Said(phrase, query.Language);
        var context = new OperationContextMarkdown(Say(Phrase.Label("operation.context.contract")));
        context.Heading(1, Say(Phrase.Label("operation.context.title")));
        context.Paragraph(Say(Phrase.Label("operation.context.preamble")));
        context.Heading(2, Say(Phrase.Label("operation.context.api")));
        context.Contract([page.Api.Name.Value, Say(OperationContextWords.Card(page.Owner, page.Api.Version.Value))]);
        if (page.VerifiedAt is { } verifiedAt)
        {
            context.Paragraph(Say(OperationContextWords.Verified(verifiedAt, page.Stale)));
        }

        if (page.Traffic is { } traffic)
        {
            context.Paragraph(Say(OperationContextWords.ApiTraffic(traffic)));
        }

        context.Heading(2, Say(Phrase.Label("ui.operations.mock")));
        IReadOnlyList<IReadOnlyList<string>> mock = page.MockAddress is { } address ? [[address]] : [];
        context.Contracts(mock, Say(Phrase.Label("ui.operations.noMock")));
        if (page.Operation is { } operation)
        {
            WriteOperation(context, Say, operation);
        }

        return context.Text();
    }

    /// <summary>The operation (its name, its key when it differs, its group), its fields, then its examples.</summary>
    private static void WriteOperation(OperationContextMarkdown context, Func<Phrase, string> say, OperationPageViewModel operation)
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

        context.Heading(2, say(Phrase.Label("operation.context.fields")));
        if (operation.Traffic is { } traffic)
        {
            context.Paragraph(say(OperationContextWords.OperationTraffic(traffic)));
        }

        context.Contracts([.. operation.Fields.Select(field => SaidLines(say, OperationContextWords.Field(field, operation.Traffic)))], say(Phrase.Label("ui.operations.noField")));
        context.Heading(2, say(Phrase.Label("ui.operations.examples")));
        if (operation.Examples.Reviewed.Count == 0)
        {
            context.Paragraph(say(Phrase.Label("ui.operations.examples.none")));
        }

        foreach (var example in operation.Examples.Reviewed)
        {
            context.Contract(SaidLines(say, OperationContextWords.Example(example, reviewed: true)));
            WriteExchange(context, say, example);
        }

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
    /// The request and the response of a reviewed example, as the page shows them, or that they are left out when a value of
    /// them may come from the traffic, a dictionary or the memory of a team (NFR-02); nothing when the last pass kept none.
    /// </summary>
    private static void WriteExchange(OperationContextMarkdown context, Func<Phrase, string> say, OperationExampleViewModel example)
    {
        if (example.Exchange is not { } exchange)
        {
            return;
        }

        if (!example.ReadableByAgents)
        {
            context.Paragraph(say(Phrase.Label("operation.context.example.withheld")));
            return;
        }

        context.Paragraph(say(Phrase.Label("ui.operations.examples.request")));
        context.Contract([say(OperationContextWords.Body(exchange.Request))]);
        context.Paragraph(say(OperationContextWords.ResponseTitle(exchange)));
        context.Contract([say(OperationContextWords.Body(exchange.Response))]);
    }

    private static IReadOnlyList<string> SaidLines(Func<Phrase, string> say, IReadOnlyList<Phrase> lines) => [.. lines.Select(say)];
}
