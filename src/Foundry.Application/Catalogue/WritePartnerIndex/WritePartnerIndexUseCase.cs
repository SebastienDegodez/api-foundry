using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WritePartnerIndexQuery"/> (FR-607, FR-202, NFR-02, NFR-07, Q1): for a person of a partner company
/// alone, else <see cref="NotAPartnerException"/>, the index of the « Portail partenaires » of their company for an agent, in
/// the format of llmstxt.org: its title, a summary in a quote, then one section per API open to the company, read in the
/// document of their company alone: its version, the day it was verified, and a link to the Markdown of each of its
/// operations (<see cref="PartnerAddress"/>). An API not open to the company is not in the document, so never in the index;
/// nothing of a team is. Every name that comes from a contract is written inline, escaped (<see cref="MarkdownInline"/>).
/// </summary>
public sealed class WritePartnerIndexUseCase(
    IKeptPartnerCataloguesGateway catalogues, IPartnerCompaniesGateway companies, IUserAuthorization authorization, IOperationContextWording wording)
{
    public async Task<string> HandleAsync(WritePartnerIndexQuery query, CancellationToken cancellationToken)
    {
        var company = authorization.PartnerCompany() ?? throw new NotAPartnerException();
        var view = await catalogues.ReadAsync(company, cancellationToken);
        var name = MarkdownInline.Of((await companies.ReadAsync(cancellationToken)).NameOf(company));
        string Say(Phrase phrase) => wording.Said(phrase, query.Language);
        var index = new OperationContextMarkdown(string.Empty);
        index.Heading(1, Say(Phrase.Label("partner.index.title", name)));
        index.Paragraph("> " + Say(Phrase.Label("partner.index.summary", name)));
        var apis = view?.Catalogue.Apis ?? [];
        if (apis.Count == 0)
        {
            index.Paragraph(Say(Phrase.Label("ui.partnerPortal.empty", name)));
        }

        foreach (var api in apis)
        {
            WriteApi(index, Say, api, view!.Content(api.Name));
        }

        return index.Text();
    }

    /// <summary>« ## acme-payments », « version 2.3.0 · vérifiée le 2027-01-06 », then a link to the Markdown of each operation, named after it, with its key.</summary>
    private static void WriteApi(OperationContextMarkdown index, Func<Phrase, string> say, PartnerApi api, PartnerApiContent? content)
    {
        index.Heading(2, MarkdownInline.Of(api.Name.Value));
        index.Paragraph(say(Phrase.Separated(Phrase.Label("ui.operations.separator"),
            [PartnerContextWords.Version(MarkdownInline.Of(api.Api.Version.Value)), PartnerContextWords.Verified(api.VerifiedAt)])));
        var operations = content?.Contract.Operations ?? [];
        if (operations.Count == 0)
        {
            index.Paragraph(say(Phrase.Label("ui.partnerPortal.operations.none")));
        }

        index.Lines(operations.Select(operation =>
            "- [" + MarkdownInline.Of(operation.Name) + "](" + PartnerAddress.Of(api.Name, operation.Name) + "): " + MarkdownInline.Of(operation.Key)));
    }
}
