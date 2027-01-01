using System.Text.RegularExpressions;
using Foundry.Api.Proposals;
using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.ContractAudits;
using Foundry.Application.Proposal;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Api.ContractAudits;

/// <summary>
/// The contract audit of the caller's team space (E1.9, E1.19): run it on every contract Foundry finds in Microcks and in
/// the team's repository, list the audited contracts, read the rules it audits with, the findings of one, download them
/// as SARIF. The SARIF report is in English whatever the person's language: it is an artefact (§11 Langues). A missing
/// <c>contract</c> is the text <c>null</c>.
/// </summary>
internal static partial class ContractAuditEndpoints
{
    internal const string SarifType = "application/sarif+json";

    public static RouteGroupBuilder MapContractAudits(this RouteGroupBuilder api)
    {
        var audits = api.MapGroup("/audits");
        audits.MapGet("", async (Paging paging, HttpContext context, CallerTeamSpace caller, ListContractAuditsUseCase list) =>
            AuditOverviewPageView.Of(AuditOverviewView.Of(await list.ListAsync(caller.Of(context), context.RequestAborted)), paging));
        audits.MapPost("", async (HttpContext context, CallerTeamSpace caller, AuditContractsUseCase audit, IHostApplicationLifetime lifetime) =>
            AuditOverviewView.Of(await audit.AuditAsync(caller.Of(context), lifetime.ApplicationStopping)));
        audits.MapGet("/rules", (HttpContext context, CallerTeamSpace caller, ListAuditRulesUseCase rules) =>
            rules.ListAsync(caller.Of(context), context.RequestAborted));
        audits.MapGet("/findings", async (string? contract, Paging paging, HttpContext context, CallerTeamSpace caller, RetrieveContractAuditUseCase retrieve) =>
            paging.Of(ContractAuditView.Of(await retrieve.RetrieveAsync(caller.Of(context), MalformedRequestException.Required(contract, "contract"), context.RequestAborted)), answer => answer.Findings, (answer, rows) => answer with { Findings = rows }));
        audits.MapGet("/sarif", async (string? contract, HttpContext context, CallerTeamSpace caller, RetrieveContractAuditUseCase retrieve) =>
        {
            var audited = await retrieve.RetrieveAsync(caller.Of(context), MalformedRequestException.Required(contract, "contract"), context.RequestAborted);
            context.Response.Headers.ContentDisposition = "attachment; filename=\"" + FileName(audited) + "\"";
            return Results.Stream(destination => ContractAuditsModule.ServeSarifAsync(destination, audited.Audit, context.RequestAborted), SarifType);
        });
        return api;
    }

    /// <summary><c>order-api-1.3.sarif</c>: the API's name and version, in lower case, dashed.</summary>
    internal static string FileName(ContractAudited audited)
    {
        var api = audited.Audit.Contract.Api.DisplayName().ToLowerInvariant();
        return Edges().Replace(NotNamed().Replace(api, "-"), string.Empty) + ".sarif";
    }

    [GeneratedRegex("[^a-z0-9.]+")]
    private static partial Regex NotNamed();

    [GeneratedRegex("^-|-$")]
    private static partial Regex Edges();
}
