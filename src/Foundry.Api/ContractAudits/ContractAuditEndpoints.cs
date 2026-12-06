using System.Text.RegularExpressions;
using Foundry.Api.Proposals;
using Foundry.Api.Security;
using Foundry.Application.ContractAudits;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Api.ContractAudits;

/// <summary>
/// The contract audit of the caller's team space (E1.9, E1.19, Java's <c>AuditResource</c>): run it on every contract
/// Foundry finds in Microcks and in the team's repository, list the audited contracts, read the rules it audits with, the
/// findings of one, download them as SARIF. The SARIF report is in English whatever the person's language: it is an
/// artefact (§11 Langues). A missing <c>contract</c> is the text <c>null</c>, as Java's <c>String.valueOf</c> reads it.
/// </summary>
internal static partial class ContractAuditEndpoints
{
    internal const string SarifType = "application/sarif+json";

    public static RouteGroupBuilder MapContractAudits(this RouteGroupBuilder api)
    {
        var audits = api.MapGroup("/audits");
        audits.MapGet("/", (HttpContext context, CallerTeamSpace caller, ListContractAuditsUseCase list) =>
            AuditOverviewView.Of(list.List(caller.Of(context))));
        audits.MapPost("/", (HttpContext context, CallerTeamSpace caller, AuditContractsUseCase audit) =>
            AuditOverviewView.Of(audit.Audit(caller.Of(context))));
        audits.MapGet("/rules", (HttpContext context, CallerTeamSpace caller, ListAuditRulesUseCase rules) =>
            rules.List(caller.Of(context)));
        audits.MapGet("/findings", (string? contract, HttpContext context, CallerTeamSpace caller, RetrieveContractAuditUseCase retrieve) =>
            ContractAuditView.Of(retrieve.Retrieve(caller.Of(context), contract ?? "null")));
        audits.MapGet("/sarif", (string? contract, HttpContext context, CallerTeamSpace caller, RetrieveContractAuditUseCase retrieve) =>
        {
            var audited = retrieve.Retrieve(caller.Of(context), contract ?? "null");
            var report = new SarifReport(MessageRuleWording.OfHttpApi(Language.English)).Write(audited.Audit);
            context.Response.Headers.ContentDisposition = "attachment; filename=\"" + FileName(audited) + "\"";
            return Results.Text(report, SarifType);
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
