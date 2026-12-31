using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The operations of a GraphQL API in the Markdown an agent reads, as its page lists them: its queries, its mutations, each with the start of what the
/// schema says of it and the address of its own Markdown, then the names of the subscriptions, which no mock answers. What Foundry could not read is said.
/// </summary>
internal static class GraphQlOperationsMarkdown
{
    internal static void Write(OperationContextMarkdown context, Func<Phrase, string> say, GraphQlOperationsViewModel page)
    {
        if (page.Reading is not GraphQlReading.Read)
        {
            context.Paragraph(say(GraphQlOperationWords.Unread(page.Reading)));
        }

        var mutations = page.Operations.ToLookup(line => line.Operation.StartsWith("MUTATION ", StringComparison.Ordinal));
        WriteGroup(context, say, page.Api.Name, "ui.graphql.queries", mutations[false]);
        WriteGroup(context, say, page.Api.Name, "ui.graphql.mutations", mutations[true]);
        if (page.Subscriptions.Count > 0)
        {
            context.Heading(3, say(Phrase.Label("ui.graphql.subscriptions")));
            context.Paragraph(say(Phrase.Label("ui.graphql.subscriptions.text")));
            context.Contract(page.Subscriptions);
        }
    }

    private static void WriteGroup(OperationContextMarkdown context, Func<Phrase, string> say, ApiName api, string title, IEnumerable<GraphQlOperationLineViewModel> lines)
    {
        foreach (var (place, line) in lines.Index())
        {
            if (place == 0)
            {
                context.Heading(3, say(Phrase.Label(title)));
            }

            context.Contract([line.Operation, .. new GraphQlWords(line.Description, null).Summary() is { } said ? [OperationContextWords.Beneath(said)] : (string[])[]]);
            if (line.Deprecated)
            {
                context.Paragraph(say(GraphQlOperationWords.Abandoned));
            }

            context.Paragraph("[" + say(Phrase.Label("api.context.operation")) + "](" + ContextAddress.Of(api, line.Operation) + ")");
        }
    }
}
