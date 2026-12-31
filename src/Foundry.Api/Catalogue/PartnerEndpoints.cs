using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The openings of an API to named partner companies (FR-601, FR-603, NFR-07), the rights checked by the use cases.
/// <c>GET /api/portal/apis/{name}/partners</c>, for an internal person: the companies the platform declares, whether the API
/// is open to each, whether the caller may change it, or the owner team where the right is missing to them, and the journal of its decisions.
/// <c>PUT …/partners/{company}</c> opens the API to the company and <c>DELETE …/partners/{company}</c> closes it again, by a
/// decision traced with the name of the caller (<c>preferred_username</c>), and answer the tab as it now is; refused with
/// <c>PartnerOpeningReservedToOwnerTeam</c> (403), <c>PartnersManagementMissing</c> (403, a member of the owner team without « Partners: Manage ») <c>PartnerCompanyUnknown</c> and <c>ApiNotInCatalogue</c> (404). <c>PUT …/partners/{company}/proposal</c> confirms the opening the import of the company proposed, the usual opening, and
/// <c>DELETE …/partners/{company}/proposal</c> dismisses it, answered and refused alike, and with <c>PartnerOpeningNotAwaited</c> (409)
/// once nothing is to be confirmed. <c>PUT /api/portal/apis/{name}/partner-masks</c>
/// (FR-602) masks an operation, a field or an example from every partner, or lifts the mask, by a decision traced alike, writes
/// the views the partners read again at once and answers the same tab; refused with <c>MalformedRequest</c> (400),
/// <c>PartnerOpeningReservedToOwnerTeam</c> and <c>PartnersManagementMissing</c> (403), <c>ApiNotInCatalogue</c> and <c>PartnerMaskTargetUnknown</c> (404) and <c>PartnerMaskRequiredField</c> (422).
/// <c>GET …/partner-masks?operation=</c>, for who manages its partners, gives what may still be masked in one operation, its fields and its
/// examples, refused alike. The « Portail partenaires », under
/// <c>/api/partner</c>, for a person of a partner company alone (<c>NotAPartner</c>, 403): <c>GET /api/partner/catalogue</c>,
/// the view of their company and the notices of the breaking changes (FR-609); <c>GET /api/partner/apis/{name}/changes</c>, these changes
/// for one API and their published guides, refused as its page is; <c>GET /api/partner/apis/{name}</c>, the page of an API open to it, an API not open answering
/// <c>PageNotFound</c> (404) exactly as one that exists nowhere; <c>GET /api/partner/search?q=</c>, the APIs, operations
/// and fields of that view of whose name each word typed starts a word; <c>GET /api/partner/apis/{name}/operations/{operation}</c>, the page of an operation of an API
/// open to it, its fields and its verified examples, <c>PageNotFound</c> as above for an operation its contract does not
/// describe; <c>GET …/operations/{operation}.md</c>, that page in Markdown (<c>text/markdown</c>); <c>GET /api/partner/llms.txt</c>,
/// the index of the portal for an agent (<c>text/plain</c>); <c>GET /api/partner/apis/{name}/client-contract?version=</c>, the
/// contract open to the company for the typed client its people generate (EP-006-S10), refused with <c>ApiNotInCatalogue</c> (404)
/// for an API not open as for one that does not exist, with <c>PartnerContractNotReady</c> (503) until the pass wrote it, and with <c>PartnerContractUnavailable</c> (404) when none will;
/// <c>GET /api/partner/client-generator</c>, the languages of these clients and their commands. Nothing of a team in any of them (FR-607, NFR-02).
/// <c>GET /api/partner-decisions</c>, for a member of the team space of the request: the
/// openings, the closings and the masks of the APIs it owns, for its decision journal.
/// </summary>
internal static class PartnerEndpoints
{
    public static RouteGroupBuilder MapPartnerOpenings(this RouteGroupBuilder api)
    {
        var partners = api.MapGroup("/portal/apis/{name}/partners").OfAnApiSeen();
        partners.MapGet("", async (string name, ReadPartnerOpeningsUseCase read, CancellationToken cancellationToken) =>
            PartnerOpeningsView.Of(await read.HandleAsync(new ReadPartnerOpeningsQuery(new ApiName(name)), cancellationToken)));
        partners.MapPut("/{company}", (string name, string company, HttpContext context, DecidePartnerOpeningUseCase decide, ReadPartnerOpeningsUseCase read,
            IHostApplicationLifetime lifetime) => DecideAsync(name, company, PartnerDecisionKind.Opening, context, decide, read, lifetime));
        partners.MapDelete("/{company}", (string name, string company, HttpContext context, DecidePartnerOpeningUseCase decide, ReadPartnerOpeningsUseCase read,
            IHostApplicationLifetime lifetime) => DecideAsync(name, company, PartnerDecisionKind.Closing, context, decide, read, lifetime));
        // #884: the opening an import proposed, confirmed or dismissed by its owner team; the use case alone asks for the right.
        partners.MapPut("/{company}/proposal", (string name, string company, HttpContext context, AnswerPartnerProposalUseCase answer, ReadPartnerOpeningsUseCase read,
            IHostApplicationLifetime lifetime) => AnswerAsync(new PartnerOpening(new ApiName(name), CompanyOf(company)), true, context, answer, read, lifetime));
        partners.MapDelete("/{company}/proposal", (string name, string company, HttpContext context, AnswerPartnerProposalUseCase answer, ReadPartnerOpeningsUseCase read,
            IHostApplicationLifetime lifetime) => AnswerAsync(new PartnerOpening(new ApiName(name), CompanyOf(company)), false, context, answer, read, lifetime));
        // EP-006-S03 (FR-602): what the owner team masks from every partner, or shows them again.
        api.MapGet("/portal/apis/{name}/partner-masks", async (string name, string? operation, Paging paging, ReadMaskablePartsUseCase read, CancellationToken cancellationToken) =>
            paging.Of(await read.HandleAsync(new ReadMaskablePartsQuery(new ApiName(name), new OperationKey(PartnerMaskBody.Written(operation, "operation"))), cancellationToken), answer => answer.Fields, (answer, rows) => answer with { Fields = rows })).OfAnApiSeen();
        api.MapPut("/portal/apis/{name}/partner-masks", MaskAsync).OfAnApiSeen();
        api.MapGet("/partner-decisions", async (HttpContext context, CallerTeamSpace caller, ListTeamPartnerDecisionsUseCase list, CancellationToken cancellationToken) =>
            TeamPartnerDecisionsView.Of(await list.HandleAsync(new ListTeamPartnerDecisionsQuery(caller.Of(context)), cancellationToken)));
        return api;
    }

    public static RouteGroupBuilder MapPartnerPortal(this RouteGroupBuilder partner)
    {
        partner.MapGet("/catalogue", async (ReadPartnerCatalogueUseCase read, CancellationToken cancellationToken) =>
            await read.HandleAsync(new ReadPartnerCatalogueQuery(), cancellationToken));
        partner.MapGet("/apis/{name}", async (string name, ReadPartnerApiUseCase read, CancellationToken cancellationToken) =>
            await read.HandleAsync(new ReadPartnerApiQuery(name), cancellationToken));
        // EP-006-S10 (FR-601, FR-607, FR-401): the contract open to the company, as foundry client generate hands it to Kiota, and
        // what « Vos outils » shows of the generator.
        partner.MapGet("/apis/{name}/client-contract", async (string name, string? version, ReadPartnerClientContractUseCase read, CancellationToken cancellationToken) =>
            ClientContractView.Of(await read.HandleAsync(
                new ReadPartnerClientContractQuery(new ApiName(name)) { Version = string.IsNullOrWhiteSpace(version) ? null : new ApiVersion(version) }, cancellationToken)));
        partner.MapGet("/client-generator", (ReadClientGeneratorUseCase read) => PartnerClientGeneratorView.Of(read.Handle(new ReadClientGeneratorQuery())));
        // EP-006-S13 (FR-609, FR-607): the breaking changes of an API open to the company whose migration guide is published.
        partner.MapGet("/apis/{name}/changes", async (string name, Paging paging, ReadPartnerChangesUseCase read, CancellationToken cancellationToken) =>
            PartnerChangesPageView.Of(await read.HandleAsync(new ReadPartnerChangesQuery(name), cancellationToken), paging));
        // EP-006-S02 (FR-607, FR-104, FR-201, FR-202, Q1): the page of an operation open to the company, its Markdown at
        // « {operation}.md » (a segment with a literal wins over a bare one), and the index of the portal, all read from the
        // document of the company alone; the Markdown and the index in the language of the request. An operation without
        // operationId is named by its verb and path (« GET /refunds »), read back by OperationSegment as on the internal portal.
        partner.MapGet("/apis/{name}/operations/{operation}", async (string name, string operation, ReadPartnerOperationUseCase read, CancellationToken cancellationToken) =>
            await read.HandleAsync(new ReadPartnerOperationQuery(name, OperationSegment.Of(operation)), cancellationToken));
        partner.MapGet("/apis/{name}/operations/{operation}.md", async (string name, string operation, HttpRequest request, ReadPartnerOperationUseCase read,
            WritePartnerOperationContextUseCase write, CancellationToken cancellationToken) =>
            Results.Text(
                write.Handle(new WritePartnerOperationContextQuery(await read.HandleAsync(new ReadPartnerOperationQuery(name, OperationSegment.Of(operation)), cancellationToken), RequestLanguage.Of(request))),
                "text/markdown; charset=utf-8")).KeptByNoCache();
        partner.MapGet("/llms.txt", async (HttpRequest request, WritePartnerIndexUseCase write, CancellationToken cancellationToken) =>
            Results.Text(await write.HandleAsync(new WritePartnerIndexQuery(RequestLanguage.Of(request)), cancellationToken), "text/plain; charset=utf-8")).KeptByNoCache();
        partner.MapGet("/search", async (string? q, SearchPartnerCatalogueUseCase search, CancellationToken cancellationToken) =>
            PartnerSearchView.Of(await search.HandleAsync(new SearchPartnerCatalogueQuery(q ?? string.Empty), cancellationToken)));
        return partner;
    }

    private static async Task<PartnerOpeningsView> DecideAsync(string name, string company, PartnerDecisionKind kind, HttpContext context,
        DecidePartnerOpeningUseCase decide, ReadPartnerOpeningsUseCase read, IHostApplicationLifetime lifetime)
    {
        var api = new ApiName(name);
        var move = new PartnerMove(new PartnerOpening(api, CompanyOf(company)), kind);
        await decide.HandleAsync(new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), move, new PartnerDecider(CallerName.Of(context).Name)), lifetime.ApplicationStopping);
        return PartnerOpeningsView.Of(await read.HandleAsync(new ReadPartnerOpeningsQuery(api), context.RequestAborted));
    }

    private static async Task<PartnerOpeningsView> AnswerAsync(PartnerOpening opening, bool confirmed, HttpContext context,
        AnswerPartnerProposalUseCase answer, ReadPartnerOpeningsUseCase read, IHostApplicationLifetime lifetime)
    {
        var command = new AnswerPartnerProposalCommand(new PartnerDecisionId(Guid.NewGuid()), opening, confirmed, new PartnerDecider(CallerName.Of(context).Name));
        await answer.HandleAsync(command, lifetime.ApplicationStopping);
        return PartnerOpeningsView.Of(await read.HandleAsync(new ReadPartnerOpeningsQuery(opening.Api), context.RequestAborted));
    }

    /// <summary>The company this segment names: a text that is no slug names none the platform declares.</summary>
    private static PartnerCompanyId CompanyOf(string company) =>
        PartnerCompanyId.IsPartnerCompany(company) ? new PartnerCompanyId(company) : throw new PartnerCompanyUnknownException(company);

    /// <summary>
    /// Masks a part of the API from the partners, or lifts the mask, then writes at once the views they read, those of the
    /// companies and the « public » one, by the very pass the host runs, so that they never wait for the next one; answers the
    /// tab as it now is.
    /// </summary>
    private static async Task<PartnerOpeningsView> MaskAsync(
        string name, PartnerMaskBody? body, HttpContext context, DecidePartnerMaskUseCase decide, ReadPartnerOpeningsUseCase read, IHostApplicationLifetime lifetime)
    {
        var api = new ApiName(name);
        var (part, kind) = (PartnerMaskBody.PartOf(body), PartnerMaskBody.KindOf(body));
        await decide.HandleAsync(new DecidePartnerMaskCommand(
            new PartnerDecisionId(Guid.NewGuid()), api, part, kind, new PartnerDecider(CallerName.Of(context).Name)), lifetime.ApplicationStopping);
        await CatalogueModule.PartnerProjectionPassOf(context.RequestServices)(PassId.New(), lifetime.ApplicationStopping);
        return PartnerOpeningsView.Of(await read.HandleAsync(new ReadPartnerOpeningsQuery(api), context.RequestAborted));
    }
}
