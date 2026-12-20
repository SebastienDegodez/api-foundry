namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WritePublicCatalogueIndexQuery"/> (A5.2, AC-01, AC-02): the index of the public APIs for an agent, in the
/// format of llmstxt.org, as the internal index is written: its title, a summary in a quote, the date of the pass, then one
/// entry per public API: a link named after it to its Markdown (<see cref="ContextAddress"/>), its version and its protocol.
/// No owner, nothing of a team. The name and the version come from a contract: they are written inline, escaped.
/// </summary>
public sealed class WritePublicCatalogueIndexUseCase(IOperationContextWording wording)
{
    public string Handle(WritePublicCatalogueIndexQuery query)
    {
        var catalogue = query.Catalogue;
        string Say(Phrase phrase) => wording.Said(phrase, query.Language);
        var index = new OperationContextMarkdown(string.Empty);
        index.Heading(1, Say(Phrase.Label("catalogue.index.title")));
        index.Paragraph("> " + Say(Phrase.Label("catalogue.public.summary")));
        if (catalogue.VerifiedAt is { } verifiedAt)
        {
            index.Paragraph(Say(OperationContextWords.Verified(verifiedAt, stale: false)));
        }

        index.Heading(2, Say(Phrase.Label("ui.catalogue.api")));
        if (catalogue.Apis.Count == 0)
        {
            index.Paragraph(Say(Phrase.Label("ui.catalogue.empty")));
        }

        index.Lines(catalogue.Apis.Select(api => "- [" + MarkdownInline.Of(api.Name) + "](" + ContextAddress.Of(new(api.Name)) + "): " + MarkdownInline.Of(Say(PublicApiWords.Notes(api)))));
        return index.Text();
    }
}
