namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WriteGuidesContextQuery"/> (P2.1, P2.3, NFR-P05): the guides of an API, each by its title, its file and the address of its
/// Markdown, or that the API has none (<see cref="GuidesMarkdown"/>).
/// </summary>
public sealed class WriteGuidesContextUseCase(IOperationContextWording wording)
{
    public string Handle(WriteGuidesContextQuery query)
    {
        string Say(Phrase phrase) => wording.Said(phrase, query.Language);
        var context = GuidesMarkdown.Started(Say, "guides.context.title", query.Api, query.Guides.Owner);
        GuidesMarkdown.WriteList(context, Say, query.Api, query.Guides.Guides);
        if (query.Guides.Guides.Count == 0)
        {
            context.Paragraph(Say(Phrase.Label("guides.context.none")));
        }

        return context.Text();
    }
}
