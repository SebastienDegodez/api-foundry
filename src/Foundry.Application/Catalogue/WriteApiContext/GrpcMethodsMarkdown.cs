namespace Foundry.Application.Catalogue;

/// <summary>
/// The methods of a gRPC service in the Markdown an agent reads, as its page lists them: what the contract says of the service, each method with the start of what
/// the contract says of it, its streams and the address of its own Markdown, then the files the contract imports and its download does not hold. What Foundry
/// could not read is said.
/// </summary>
internal static class GrpcMethodsMarkdown
{
    /// <summary>The characters given of what the contract says of the service, then of each method.</summary>
    private const int Description = 2_000;
    private const int Summary = 200;

    internal static void Write(OperationContextMarkdown context, Func<Phrase, string> say, GrpcMethodsViewModel page)
    {
        if (page.Reading is not GrpcReading.Read)
        {
            context.Paragraph(say(GrpcMethodWords.Unread(page.Reading)));
        }

        if (page.Description is { } description)
        {
            context.Paragraph(say(Phrase.Label("operation.context.description")));
            AnswerParts.WriteStart(context, say, description, Description, "grpc.context.text.cut");
        }

        if (page.Deprecated)
        {
            context.Paragraph(say(Phrase.Label("ui.grpc.service.deprecated")));
        }

        context.Heading(3, say(Phrase.Label("ui.grpc.methods")));
        if (page.Methods.Count == 0)
        {
            context.Paragraph(say(Phrase.Label("ui.operations.none")));
        }

        foreach (var line in page.Methods)
        {
            WriteMethod(context, say, page, line);
        }

        if (page.Imports.Count > 0)
        {
            context.Heading(3, say(Phrase.Label("ui.grpc.imports")));
            context.Paragraph(say(Phrase.Label("ui.grpc.imports.text")));
            context.Contract(page.Imports);
        }
    }

    private static void WriteMethod(OperationContextMarkdown context, Func<Phrase, string> say, GrpcMethodsViewModel page, GrpcMethodLineViewModel line)
    {
        context.Contract([line.Method, .. line.Description is { } said ? [OperationContextWords.Beneath(AnswerParts.StartOf(said, Summary))] : (string[])[]]);
        if (line.Deprecated)
        {
            context.Paragraph(say(Phrase.Label("ui.grpc.method.deprecated")));
        }

        if (line.Streams is { } streams)
        {
            context.Paragraph(say(GrpcMethodWords.Streams(streams.Sent, streams.Received)));
        }

        context.Paragraph("[" + say(Phrase.Label("api.context.operation")) + "](" + ContextAddress.Of(page.Api.Name, line.Method) + ")");
    }
}
