using Foundry.Application.Shared.Contract;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WriteOperationContextQuery"/> (FR-201, FR-206, NFR-02, NFR-03, NFR-05): the page of an operation
/// written in Markdown for an agent, in the order of the page and with its words (<see cref="IOperationContextWording"/>):
/// the card of the API, the date of its last verification (« ancienne » once stale), the address of its mock, the operation,
/// the fields of its request with their type and rules, then its examples reviewed and delivered and, apart, those the
/// team's rule accepted. It writes what the page holds and nothing else: no other operation of the API, nothing read
/// elsewhere. Each text that comes from the contract is in a block announced as such, which no text of the contract can
/// close (<see cref="ContractTextBlock"/>, Q3); the hours are written in UTC.
/// </summary>
public sealed class WriteOperationContextUseCase(IOperationContextWording wording)
{
    public string Handle(WriteOperationContextQuery query)
    {
        var page = query.Page;
        var words = new OperationContextWords(wording, query.Language);
        var context = new OperationContextMarkdown(words.Label("operation.context.contract"));
        context.Heading(1, words.Label("operation.context.title"));
        context.Paragraph(words.Label("operation.context.preamble"));
        context.Heading(2, words.Label("operation.context.api"));
        context.Contract([page.Api.Name.Value, words.Card(page.Owner, page.Api.Version.Value)]);
        if (page.VerifiedAt is { } verifiedAt)
        {
            context.Paragraph(words.Verified(verifiedAt, page.Stale));
        }

        context.Heading(2, words.Label("ui.operations.mock"));
        IReadOnlyList<IReadOnlyList<string>> mock = page.MockAddress is { } address ? [[address]] : [];
        context.Contracts(mock, words.Label("ui.operations.noMock"));
        if (page.Operation is { } operation)
        {
            WriteOperation(context, words, operation);
        }

        return context.Text();
    }

    /// <summary>The operation (its name, its key when it differs, its group), its fields, then its examples.</summary>
    private static void WriteOperation(OperationContextMarkdown context, OperationContextWords words, OperationPageViewModel operation)
    {
        context.Heading(2, words.Label("operation.context.operation"));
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
        context.Heading(2, words.Label("operation.context.fields"));
        context.Contracts([.. operation.Fields.Select(words.Field)], words.Label("ui.operations.noField"));
        context.Heading(2, words.Label("ui.operations.examples"));
        context.Contracts([.. operation.Examples.Reviewed.Select(example => words.Example(example, reviewed: true))], words.Label("ui.operations.examples.none"));
        if (operation.Examples.Automatic.Count > 0)
        {
            context.Heading(3, words.Label("ui.operations.examples.automaticTitle"));
            foreach (var example in operation.Examples.Automatic)
            {
                context.Contract(words.Example(example, reviewed: false));
            }
        }
    }
}
