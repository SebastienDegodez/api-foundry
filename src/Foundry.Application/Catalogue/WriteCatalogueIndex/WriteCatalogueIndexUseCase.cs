namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WriteCatalogueIndexQuery"/> (FR-202, NFR-02, NFR-03): the index of the catalogue for an agent, in the
/// format of llmstxt.org (Q1): its title, a summary in a quote, the date of the last verification of the catalogue
/// (« ancienne » once stale), then one section of the APIs of the internal view, one entry per API in the order of the
/// catalogue: a link named after the API to its Markdown (<see cref="ContextAddress"/>), then its owner, its version and its
/// protocol, as the card says them, and its import date when no team owns it (A4.2). The name and the version come from a contract: they are written inline, escaped
/// (<see cref="MarkdownInline"/>). It writes what the catalogue holds and nothing else: no audit, nothing private to a team.
/// </summary>
public sealed class WriteCatalogueIndexUseCase(IOperationContextWording wording)
{
    public string Handle(WriteCatalogueIndexQuery query)
    {
        var catalogue = query.Catalogue;
        string Say(Phrase phrase) => wording.Said(phrase, query.Language);
        var index = new OperationContextMarkdown(string.Empty);
        index.Heading(1, Say(Phrase.Label("catalogue.index.title")));
        index.Paragraph("> " + Say(Phrase.Label("catalogue.index.summary")));
        if (catalogue.VerifiedAt is { } verifiedAt)
        {
            index.Paragraph(Say(OperationContextWords.Verified(verifiedAt, catalogue.Stale)));
        }

        index.Heading(2, Say(Phrase.Label("ui.catalogue.api")));
        if (catalogue.Apis.Count == 0)
        {
            index.Paragraph(Say(Phrase.Label("ui.catalogue.empty")));
        }

        index.Lines(catalogue.Apis.Select(api => "- [" + MarkdownInline.Of(api.Api.Name.Value) + "](" + ContextAddress.Of(api.Api.Name) + "): " + MarkdownInline.Of(Say(Notes(api)))));
        return index.Text();
    }

    /// <summary>« payments-team · version 2.3.0 · REST »; « Sans propriétaire · version 1.4.0 · REST · importée le … » for an API no team owns (A4.2).</summary>
    private static Phrase Notes(CatalogueApiViewModel api) =>
        Phrase.Separated(Phrase.Label("ui.operations.separator"),
            [OperationContextWords.Card(api.Owner, api.Api.Version.Value), Phrase.Label("ui.catalogue.protocol." + api.Protocol), .. api.Owner.IsCommon() ? [ApiContextWords.Imported(api.ImportedAt)] : Array.Empty<Phrase>()]);
}
