using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WriteApiContextQuery"/> (FR-201, NFR-02, NFR-03, NFR-05): the fiche of an API written in Markdown for an
/// agent, with the words of the card in the catalogue and of the page of the API (<see cref="IOperationContextWording"/>):
/// the name and the card line, its protocol, the date of its last verification (« ancienne » once stale), the operations
/// observed in the traffic counted; then its dated facts as the card says them (divergences, examples, audit, import or
/// proposed contract, <see cref="ApiContextWords"/>); the address of its mock, except for an Events API, which has none; that of its contract in force as a file, when it can be downloaded; and each operation of the version in force,
/// with the address of its own Markdown (<see cref="ContextAddress"/>, EP-002-S01); for an Events API, its direction and the names of its messages too; for a GraphQL API, its queries then its mutations, each with what its schema says of it (<see cref="GraphQlOperationsMarkdown"/>); for a gRPC service, what its contract says of it, then its methods, each with its streams and what this contract says of it (<see cref="GrpcMethodsMarkdown"/>); then the guides of its owner team, each with the address of its own. It writes what the card and the page hold
/// and nothing else: nothing private to a team, no value of the traffic, nothing read elsewhere. Of an API no team owns it writes the name, the card line, the protocol and the import date, and stops there (A4.2). Each text that comes from
/// the contract is in a block announced as such (<see cref="ContractTextBlock"/>); the hours are written in UTC.
/// </summary>
public sealed class WriteApiContextUseCase(IOperationContextWording wording)
{
    public string Handle(WriteApiContextQuery query)
    {
        var page = query.Page;
        string Say(Phrase phrase) => wording.Said(phrase, query.Language);
        var card = query.Catalogue.Apis.FirstOrDefault(api => api.Api.Name == page.Api.Name);
        var context = new OperationContextMarkdown(Say(Phrase.Label("operation.context.contract")));
        context.Heading(1, Say(Phrase.Label("api.context.title")));
        context.Paragraph(Say(Phrase.Label("api.context.preamble")));
        context.Heading(2, Say(Phrase.Label("operation.context.api")));
        context.Contract([page.Api.Name.Value, Say(OperationContextWords.Card(page.Owner, page.Api.Version.Value))]);
        if (card is not null)
        {
            context.Paragraph(Say(ApiContextWords.Protocol(card)));
        }

        if (page.Owner.IsCommon())
        {
            context.Paragraph(Say(ApiContextWords.Imported(page.ImportedAt)));
            return context.Text();
        }

        if (page.VerifiedAt is { } verifiedAt)
        {
            context.Paragraph(Say(OperationContextWords.Verified(verifiedAt, page.Stale)));
        }

        if (page.Traffic is { } traffic)
        {
            context.Paragraph(Say(OperationContextWords.ApiTraffic(traffic)));
        }

        if (card is not null)
        {
            context.Heading(2, Say(Phrase.Label("api.context.facts")));
            foreach (var fact in ApiContextWords.Facts(card))
            {
                context.Paragraph(Say(fact));
            }
        }

        if (!page.ServesEvents())
        {
            context.Heading(2, Say(Phrase.Label("ui.operations.mock")));
            IReadOnlyList<IReadOnlyList<string>> mock = page.MockAddress is { } address ? [[address]] : [];
            context.Contracts(mock, Say(GrpcMarkdown.NoMock(page.ServesGrpc())));
        }

        if (page.Downloadable)
        {
            context.Heading(2, Say(Phrase.Label("api.context.contract")));
            context.Paragraph("[" + Say(Phrase.Label("ui.api.contract.download")) + "](" + ContextAddress.OfContract(page.Api.Name) + ")");
        }

        WriteOperations(context, Say, query);
        GuidesMarkdown.WriteList(context, Say, page.Api.Name, query.Guides);
        return context.Text();
    }

    /// <summary>Each operation of the version in force (its name, its key when it differs, its group), then the link to its Markdown.</summary>
    private static void WriteOperations(OperationContextMarkdown context, Func<Phrase, string> say, WriteApiContextQuery query)
    {
        var page = query.Page;
        context.Heading(2, say(Phrase.Label("ui.catalogue.operations")));
        if (query.GraphQl is { } graphQl)
        {
            GraphQlOperationsMarkdown.Write(context, say, graphQl);
            return;
        }

        if (query.Grpc is { } grpc)
        {
            GrpcMethodsMarkdown.Write(context, say, grpc);
            return;
        }

        if (page.Operations.Count == 0)
        {
            context.Paragraph(say(Phrase.Label("ui.operations.none")));
        }

        var channels = query.Channels.ToLookup(channel => channel.Operation);
        var link = say(Phrase.Label("api.context.operation"));
        foreach (var operation in page.Operations)
        {
            List<string> named = [operation.Operation];
            if (operation.Key != operation.Operation)
            {
                named.Add(operation.Key);
            }

            if (operation.Group is { } group)
            {
                named.Add(group);
            }

            var channel = channels[operation.Operation].FirstOrDefault();
            context.Contract([.. named, .. (channel?.Channel?.Messages ?? []).Select((message, place) => say(ChannelWords.MessageLine(message, place)))]);
            if (channel is not null)
            {
                context.Paragraph(say(channel.Channel is { } read ? ChannelWords.Direction(read) : ChannelWords.Unread(channel.Reading)));
            }

            var address = page.ServesEvents() ? ContextAddress.OfChannel(page.Api.Name, operation.Operation) : ContextAddress.Of(page.Api.Name, operation.Operation);
            context.Paragraph("[" + link + "](" + address + ")");
        }
    }
}
