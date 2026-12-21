using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The openings of an API to named partner companies (FR-601, FR-603, NFR-07), the rights checked by the use cases.
/// <c>GET /api/portal/apis/{name}/partners</c>, for an internal person: the companies the platform declares, whether the API
/// is open to each, whether the caller of its owner team may change it, and the journal of its decisions.
/// <c>PUT …/partners/{company}</c> opens the API to the company and <c>DELETE …/partners/{company}</c> closes it again, by a
/// decision traced with the name of the caller (<c>preferred_username</c>), and answer the tab as it now is; refused with
/// <c>PartnerOpeningReservedToOwnerTeam</c> (403) and <c>PartnerCompanyUnknown</c> (404). The « Portail partenaires », under
/// <c>/api/partner</c>, for a person of a partner company alone (<c>NotAPartner</c>, 403): <c>GET /api/partner/catalogue</c>,
/// the view of their company; <c>GET /api/partner/apis/{name}</c>, the page of an API open to it, an API not open answering
/// <c>PageNotFound</c> (404) exactly as one that exists nowhere; <c>GET /api/partner/search?q=</c>, the APIs of that view whose
/// name each word typed starts; <c>GET /api/partner/apis/{name}/operations/{operation}</c>, the page of an operation of an API
/// open to it, its fields and its verified examples, <c>PageNotFound</c> as above for an operation its contract does not
/// describe; <c>GET …/operations/{operation}.md</c>, that page in Markdown (<c>text/markdown</c>); <c>GET /api/partner/llms.txt</c>,
/// the index of the portal for an agent (<c>text/plain</c>). Nothing of a team in any of them (FR-607, NFR-02).
/// <c>GET /api/partner-decisions</c>, for a member of the team space of the request: the
/// openings and the closings of the APIs it owns, for its decision journal.
/// </summary>
internal static class PartnerEndpoints
{
    public static RouteGroupBuilder MapPartnerOpenings(this RouteGroupBuilder api)
    {
        var partners = api.MapGroup("/portal/apis/{name}/partners");
        partners.MapGet("", async (string name, ReadPartnerOpeningsUseCase read, CancellationToken cancellationToken) =>
            PartnerOpeningsView.Of(await read.HandleAsync(new ReadPartnerOpeningsQuery(new ApiName(name)), cancellationToken)));
        partners.MapPut("/{company}", (string name, string company, HttpContext context, DecidePartnerOpeningUseCase decide, ReadPartnerOpeningsUseCase read,
            IHostApplicationLifetime lifetime) => DecideAsync(name, company, PartnerDecisionKind.Opening, context, decide, read, lifetime));
        partners.MapDelete("/{company}", (string name, string company, HttpContext context, DecidePartnerOpeningUseCase decide, ReadPartnerOpeningsUseCase read,
            IHostApplicationLifetime lifetime) => DecideAsync(name, company, PartnerDecisionKind.Closing, context, decide, read, lifetime));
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
                "text/markdown; charset=utf-8"));
        partner.MapGet("/llms.txt", async (HttpRequest request, WritePartnerIndexUseCase write, CancellationToken cancellationToken) =>
            Results.Text(await write.HandleAsync(new WritePartnerIndexQuery(RequestLanguage.Of(request)), cancellationToken), "text/plain; charset=utf-8"));
        partner.MapGet("/search", async (string? q, SearchPartnerCatalogueUseCase search, CancellationToken cancellationToken) =>
            await search.HandleAsync(new SearchPartnerCatalogueQuery(q ?? string.Empty), cancellationToken));
        return partner;
    }

    private static async Task<PartnerOpeningsView> DecideAsync(string name, string company, PartnerDecisionKind kind, HttpContext context,
        DecidePartnerOpeningUseCase decide, ReadPartnerOpeningsUseCase read, IHostApplicationLifetime lifetime)
    {
        var api = new ApiName(name);
        // A text that is no slug names no company the platform declares.
        var partner = PartnerCompanyId.IsPartnerCompany(company) ? new PartnerCompanyId(company) : throw new PartnerCompanyUnknownException(company);
        var move = new PartnerMove(new PartnerOpening(api, partner), kind);
        await decide.HandleAsync(new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), move, new PartnerDecider(CallerName.Of(context).Name)), lifetime.ApplicationStopping);
        return PartnerOpeningsView.Of(await read.HandleAsync(new ReadPartnerOpeningsQuery(api), context.RequestAborted));
    }
}

/// <summary>The « Partenaires » tab of the page of an API, each decision's kind written <c>opening</c> or <c>closing</c>.</summary>
internal sealed record PartnerOpeningsView(string Api, bool Changeable, IReadOnlyList<PartnerCompanyOpeningViewModel> Companies, IReadOnlyList<PartnerDecisionView> Decisions)
{
    public static PartnerOpeningsView Of(PartnerOpeningsViewModel openings) => new(
        openings.Api.Value, openings.Changeable, openings.Companies,
        [.. openings.Decisions.Select(decision => new PartnerDecisionView(decision.By, decision.At, decision.Company, decision.CompanyName,
            decision.Kind == PartnerDecisionKind.Opening ? "opening" : "closing"))]);
}

/// <summary>One decision of the journal of an API: who, when, which company, <c>opening</c> or <c>closing</c>.</summary>
internal sealed record PartnerDecisionView(string By, DateTimeOffset At, string Company, string CompanyName, string Kind);

/// <summary>The openings and the closings of the APIs of a team space, for its decision journal, each kind written <c>opening</c> or <c>closing</c>.</summary>
internal sealed record TeamPartnerDecisionsView(IReadOnlyList<TeamPartnerDecisionView> Decisions)
{
    public static TeamPartnerDecisionsView Of(TeamPartnerDecisionsViewModel decisions) =>
        new([.. decisions.Decisions.Select(decision => new TeamPartnerDecisionView(decision.Api.Value, decision.By, decision.At, decision.Company, decision.CompanyName,
            decision.Kind == PartnerDecisionKind.Opening ? "opening" : "closing"))]);
}

/// <summary>One of them: the API, who, when, which company, <c>opening</c> or <c>closing</c>.</summary>
internal sealed record TeamPartnerDecisionView(string Api, string By, DateTimeOffset At, string Company, string CompanyName, string Kind);
