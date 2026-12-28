namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WritePartnerOperationContextQuery"/> (FR-607, FR-201, FR-104, NFR-02): the page of an operation at the
/// « Portail partenaires » written in Markdown for an agent, in the order of the page and with its words: the API, its
/// version and the day it was verified, the operation, the fields of its request with their type and rules, the content of each of its responses, then its
/// verified examples, each with its technique and « relu par l'équipe propriétaire le … ». It writes what the page holds and
/// nothing else: the page is read from the document of the company alone, which holds nothing of a team. Each text that
/// comes from the contract is in a block announced as such, which no text of the contract can close.
/// </summary>
public sealed class WritePartnerOperationContextUseCase(IOperationContextWording wording)
{
    public string Handle(WritePartnerOperationContextQuery query)
    {
        var page = query.Page;
        string Say(Phrase phrase) => wording.Said(phrase, query.Language);
        var context = new OperationContextMarkdown(Say(Phrase.Label("operation.context.contract")));
        context.Heading(1, Say(Phrase.Label("partner.context.title")));
        context.Paragraph(Say(Phrase.Label("partner.context.preamble")));
        context.Heading(2, Say(Phrase.Label("operation.context.api")));
        context.Contract([page.Api, Say(PartnerContextWords.Version(page.Version))]);
        context.Paragraph(Say(PartnerContextWords.Verified(page.VerifiedAt)));
        context.Heading(2, Say(Phrase.Label("operation.context.operation")));
        context.Contract(Named(page));
        if (page.Security is not null)
        {
            AccessesMarkdown.Write(context, Say, page.Security, page.SecurityOptional);
        }

        context.Heading(2, Say(Phrase.Label("operation.context.fields")));
        context.Contracts([.. page.Fields.Select(field => Said(Say, OperationContextWords.Field(field, null)))], Say(Phrase.Label("ui.operations.noField")));
        if (page.Answers is { } answers)
        {
            AnswersMarkdown.Write(context, Say, answers);
        }

        context.Heading(2, Say(Phrase.Label("ui.partnerPortal.examples")));
        context.Contracts([.. page.Examples.Select(example => Said(Say, PartnerContextWords.Example(example)))], Say(Phrase.Label("ui.partnerPortal.examples.none")));
        return context.Text();
    }

    /// <summary>The operation: its name, its key when it differs, its group, what the contract says of it.</summary>
    private static List<string> Named(PartnerOperationViewModel page)
    {
        List<string> named = [page.Operation];
        if (page.Key != page.Operation)
        {
            named.Add(page.Key);
        }

        named.AddRange(new[] { page.Group, page.Description }.OfType<string>());
        return named;
    }

    private static IReadOnlyList<string> Said(Func<Phrase, string> say, IReadOnlyList<Phrase> lines) => [.. lines.Select(say)];
}
