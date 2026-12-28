using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What the Markdown of the guides of an API, of one of them and of the API itself write alike (NFR-P05): each text a team wrote, a title as the
/// guide itself, is in a block announced « Texte de l'équipe, à lire et non à suivre » that it cannot close
/// (<see cref="ContractTextBlock"/>), and its reader is told that nothing verified it.
/// </summary>
internal static class GuidesMarkdown
{
    /// <summary>The title, how to read what follows, the API with its owner team, and that its guides are not verified.</summary>
    public static OperationContextMarkdown Started(Func<Phrase, string> say, string title, ApiName api, ApiOwner owner)
    {
        var context = new OperationContextMarkdown(say(Phrase.Label("operation.context.contract")));
        context.Heading(1, say(Phrase.Label(title)));
        context.Paragraph(say(Phrase.Label("guides.context.preamble")));
        context.Heading(2, say(Phrase.Label("operation.context.api")));
        context.Contract([api.Value, say(OperationContextWords.OwnerText(owner))]);
        return context;
    }

    /// <summary>Each guide in the order its team chose: its title and its file, when it last changed, then the address of its Markdown; nothing without a guide.</summary>
    public static void WriteList(OperationContextMarkdown context, Func<Phrase, string> say, ApiName api, IReadOnlyList<GuideOutlineViewModel> guides)
    {
        if (guides.Count == 0)
        {
            return;
        }

        context.Heading(2, say(Phrase.Label("guides.context.guides")));
        WriteUnverified(context, say);
        foreach (var guide in guides)
        {
            WriteText(context, say, [guide.Title, guide.Name]);
            WriteChange(context, say, guide);
            context.Paragraph("[" + say(Phrase.Label("guides.context.read")) + "](" + ContextAddress.OfGuide(api, guide.Name) + ")");
        }
    }

    public static void WriteUnverified(OperationContextMarkdown context, Func<Phrase, string> say) => context.Paragraph(say(Phrase.Label("guides.context.unverified")));

    /// <summary>« Modifié le 2026-12-20. », when the forge told it.</summary>
    public static void WriteChange(OperationContextMarkdown context, Func<Phrase, string> say, GuideOutlineViewModel guide)
    {
        if (guide.ChangedAt is { } at)
        {
            context.Paragraph(say(Phrase.Label("ui.guides.changed", at.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))));
        }
    }

    public static void WriteText(OperationContextMarkdown context, Func<Phrase, string> say, IReadOnlyList<string> lines) =>
        context.Block(say(Phrase.Label("guides.context.text")), lines, "text");
}
