using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WriteOperationContextQuery"/> (FR-201, FR-206, NFR-02, NFR-03, NFR-05): the page of an operation
/// written in Markdown for an agent, in the order of the page and with its words (<see cref="IOperationContextWording"/>):
/// the card of the API, the date of its last verification (« ancienne » once stale), the address of its mock, the operation,
/// the operations observed in the traffic counted, the fields of its request with their type and rules and, once the
/// operation was observed, the calls of recette traffic each appears in (EP-001-S11), then its examples reviewed and delivered and, apart, those the
/// team's rule accepted. It writes what the page holds and nothing else: no other operation of the API, nothing read
/// elsewhere. Each text that comes from the contract is in a block announced as such, which no text of the contract can
/// close (<see cref="ContractTextBlock"/>, Q3); the hours are written in UTC.
/// </summary>
public sealed class WriteOperationContextUseCase(IOperationContextWording wording)
{
    public string Handle(WriteOperationContextQuery query)
    {
        var page = query.Page;
        string Say(Phrase phrase) => Said(phrase, query.Language);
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
        context.Heading(2, say(Phrase.Label("operation.context.fields")));
        if (operation.Traffic is { } traffic)
        {
            context.Paragraph(say(OperationContextWords.OperationTraffic(traffic)));
        }

        context.Contracts([.. operation.Fields.Select(field => SaidLines(say, OperationContextWords.Field(field, operation.Traffic)))], say(Phrase.Label("ui.operations.noField")));
        context.Heading(2, say(Phrase.Label("ui.operations.examples")));
        context.Contracts(
            [.. operation.Examples.Reviewed.Select(example => SaidLines(say, OperationContextWords.Example(example, reviewed: true)))],
            say(Phrase.Label("ui.operations.examples.none")));
        if (operation.Examples.Automatic.Count > 0)
        {
            context.Heading(3, say(Phrase.Label("ui.operations.examples.automaticTitle")));
            foreach (var example in operation.Examples.Automatic)
            {
                context.Contract(SaidLines(say, OperationContextWords.Example(example, reviewed: false)));
            }
        }
    }

    private static IReadOnlyList<string> SaidLines(Func<Phrase, string> say, IReadOnlyList<Phrase> lines) => [.. lines.Select(say)];

    /// <summary>A phrase said in <paramref name="language"/> with the words of the page.</summary>
    private string Said(Phrase phrase, Language language) => phrase switch
    {
        Written written => written.Value,
        Labelled labelled => wording.Label(language, labelled.Key, [.. labelled.Parameters.Select(parameter => Said(parameter, language))]),
        LabelledOr labelled => wording.LabelOr(language, labelled.Key, labelled.Fallback),
        _ => string.Concat(((Sequence)phrase).Parts.Select(part => Said(part, language))),
    };
}
