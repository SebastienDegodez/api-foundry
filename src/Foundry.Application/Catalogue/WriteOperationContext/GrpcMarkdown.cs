namespace Foundry.Application.Catalogue;

/// <summary>
/// What an agent reads of a gRPC service: its methods by their name, that Foundry does not give it their messages yet, and where they are;
/// never that a method has no field, nor that no mock answers.
/// </summary>
internal static class GrpcMarkdown
{
    /// <summary>Why no address of a mock is given: Microcks answers gRPC on a port of its own, which the page of each method gives.</summary>
    internal static Phrase NoMock(bool grpc) => Phrase.Label(grpc ? "ui.grpc.mock.address" : "ui.operations.noMock");

    internal static void Write(OperationContextMarkdown context, Func<Phrase, string> say, ApiOperationViewModel page, string method)
    {
        context.Heading(2, say(Phrase.Label("operation.context.operation")));
        context.Contract([method]);
        context.Paragraph(say(Phrase.Label("grpc.context.unread")));
        if (page.Downloadable)
        {
            context.Paragraph("[" + say(Phrase.Label("ui.api.contract.download")) + "](" + ContextAddress.OfContract(page.Api.Name) + ")");
        }
    }
}
