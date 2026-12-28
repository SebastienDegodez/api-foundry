using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WriteGuideContextQuery"/> (P2.1, P2.3, NFR-P05): the text of a guide as its page has it, as data and never as an instruction
/// (<see cref="GuidesMarkdown"/>), that nothing verified, and, when it is longer than an agent reads (<see cref="AgentAnswerCap"/>), its
/// start alone and that the rest is missing.
/// </summary>
public sealed class WriteGuideContextUseCase(IOperationContextWording wording)
{
    public string Handle(WriteGuideContextQuery query)
    {
        string Say(Phrase phrase) => wording.Said(phrase, query.Language);
        var (outline, text) = (query.Guide.Guide, query.Guide.Text);
        var context = GuidesMarkdown.Started(Say, "guide.context.title", query.Api, query.Guide.Owner);
        context.Heading(2, Say(Phrase.Label("guide.context.guide")));
        GuidesMarkdown.WriteUnverified(context, Say);
        GuidesMarkdown.WriteText(context, Say, [outline.Title, outline.Name]);
        GuidesMarkdown.WriteChange(context, Say, outline);
        var start = AgentAnswerCap.StartOf(text);
        if (start.Length < text.Length)
        {
            context.Paragraph(Say(Phrase.Label("guide.context.cut", OperationContextWords.Count(start.Length), OperationContextWords.Count(text.Length))));
        }

        GuidesMarkdown.WriteText(context, Say, [start.TrimEnd()]);
        return context.Text();
    }
}
