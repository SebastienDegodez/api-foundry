using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.AsyncApi;
using Foundry.Infrastructure.GraphQl;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The reader of the contracts examples are designed from (E1.11): an OpenAPI 3.x one as <paramref name="rest"/> reads it, and an
/// AsyncAPI 2.x or 3.x one by its messages, told as requests (<see cref="TranslatedEvents"/>) that the same reader reads (<see cref="OpenApiContractReader.Messages"/>), and
/// a GraphQL schema by its queries and its mutations, told so too (<see cref="TranslatedGraphQl"/>).
/// Whoever needs calls (scenarios, traffic, workflows) reads a REST contract only, and is refused any other.
/// </summary>
internal sealed class GeneratedContractReader(IContractReaderGateway rest) : IContractReaderGateway
{
    public ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken) => rest.ReadAsync(document, cancellationToken);

    public async ValueTask<IExampleContract> ExampleContractAsync(ContractDocument document, CancellationToken cancellationToken)
    {
        if (TranslatedEvents.Of(document.Content) is { } events)
        {
            return OfEvents(document, events);
        }

        return TranslatedGraphQl.Of(document.Content) is { } graphQl ? OfGraphQl(document, graphQl) : await rest.ReadAsync(document, cancellationToken);
    }

    private static EventContract OfEvents(ContractDocument document, TranslatedEvents events)
    {
        if (events.Info() is not ({ } name, { } version))
        {
            throw new ContractNotSupportedException(document.Name);
        }

        var requests = events.Messages.Any(message => message.Request is not null)
            ? OpenApiContractReader.Messages(new ContractDocument(document.Name, events.OpenApi))
            : null;
        return new EventContract(ApiIdentity.Of(name, version), new EventMessages([.. events.Messages.Select(message => Told(message, requests))]));
    }

    private static GraphQlContract OfGraphQl(ContractDocument document, TranslatedGraphQl schema)
    {
        var heading = schema.Heading ?? throw new GraphQlSchemaUnnamedException();
        var requests = schema.Designs().Select(design => OpenApiContractReader.GraphQlCalls(new ContractDocument(document.Name, design))).ToList();
        return new GraphQlContract(ApiIdentity.Of(heading.Name, heading.Version), new GraphQlCalls([.. schema.Calls.Select(call => Told(call, requests))], schema.AnswerTypes()));
    }

    private static IGraphQlCall Told(TranslatedCall call, IReadOnlyList<RestContract> requests) =>
        call.Request is { } request && requests.Select(some => some.ExchangedBy(new OperationKey(request))).FirstOrDefault(found => found is not null) is { } exchanged
            ? new GraphQlCall(new GraphQlQuery(call.Query, call.Answer!), exchanged)
            : new UnservedGraphQlCall(call.Query.Key, call.Unserved ?? GapReason.AnswerNotDescribed);

    private static IEventMessage Told(TranslatedMessage message, RestContract? requests) =>
        message.Request is { } request && requests?.RequestOf(new OperationKey(request)) is { } carried
            ? new EventMessage(message.Key, carried)
            : new UnsentMessage(message.Key, message.Unsent ?? GapReason.ContentNotDescribed);
}
