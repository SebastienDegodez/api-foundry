namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WritePublicApiContextQuery"/> (A5.2, AC-02): the Markdown of a public API for an agent that is not signed
/// in: its name, version and protocol, the date of the pass, what its contract says of it, then each operation of the
/// version in force with the fields of its request. Nothing of a team: no owner, no traffic, no divergence, no audit, no
/// example, no mock address. Each text that comes from the contract is in a block announced as such.
/// </summary>
public sealed class WritePublicApiContextUseCase(IOperationContextWording wording)
{
    public string Handle(WritePublicApiContextQuery query)
    {
        var (api, verifiedAt) = query.Context;
        string Say(Phrase phrase) => wording.Said(phrase, query.Language);
        var context = new OperationContextMarkdown(Say(Phrase.Label("operation.context.contract")));
        context.Heading(1, Say(Phrase.Label("api.context.title")));
        context.Paragraph(Say(Phrase.Label("api.public.preamble")));
        context.Heading(2, Say(Phrase.Label("operation.context.api")));
        context.Contract([api.Name, Say(PublicApiWords.Notes(api))]);
        if (verifiedAt is { } at)
        {
            context.Paragraph(Say(OperationContextWords.Verified(at, stale: false)));
        }

        if (api.Operations?.Description is { } description)
        {
            context.Contract([description]);
        }

        context.Heading(2, Say(Phrase.Label("ui.catalogue.operations")));
        var operations = api.Operations?.Operations ?? [];
        if (operations.Count == 0)
        {
            context.Paragraph(Say(Phrase.Label("ui.operations.none")));
        }

        foreach (var operation in operations)
        {
            WriteOperation(context, Say, operation);
        }

        return context.Text();
    }

    /// <summary>The operation (its name, its key when it differs, its group, what the contract says of it), then each field of its request.</summary>
    private static void WriteOperation(OperationContextMarkdown context, Func<Phrase, string> say, CatalogueOperation operation)
    {
        List<string> named = [operation.Name];
        if (operation.Key != operation.Name)
        {
            named.Add(operation.Key);
        }

        if (operation.Group is { } group)
        {
            named.Add(group);
        }

        if (operation.Description is { } description)
        {
            named.Add(description);
        }

        context.Contract(named);
        if (operation.Fields.Count > 0)
        {
            var required = say(Phrase.Label("ui.operations.required"));
            context.Contract([.. operation.Fields.Select(field =>
                string.Join(" · ", new[] { field.Name, field.Place, field.Type.Kind, field.Required ? required : null }.OfType<string>()))]);
        }
    }
}
