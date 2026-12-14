using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;

namespace Foundry.Api.Traffic;

/// <summary>
/// The OpenAPI consolidated from the traffic of a flow of the caller's team space that has no contract (E2.4; Generate
/// screen, zone 1, « Contract from traffic »): previewed with the checks of E1.10
/// (<c>GET /api/traffic/contracts?flow=</c>), then downloaded with the digest of that preview
/// (<c>GET /api/traffic/contracts/file?flow=&amp;previewed=</c>): the preview proposes the contract to the team space
/// (FR-107) and the download reads that proposed contract, so that calls received or forgotten since never change the file.
/// Translates the request into the use cases' inputs; the rules live in Test design and Proposal and decision.
/// </summary>
internal static class TrafficContractEndpoints
{
    public const string Yaml = "application/yaml";

    public static RouteGroupBuilder MapTrafficContracts(this RouteGroupBuilder api)
    {
        var contracts = api.MapGroup("/traffic/contracts");
        contracts.MapGet("", async (string? flow, HttpContext context, CallerTeamSpace caller, PreviewTrafficContractUseCase preview, IHostApplicationLifetime lifetime) =>
            TrafficContractPreviewView.Of(await preview.PreviewAsync(new PreviewTrafficContractQuery(caller.Of(context), Required(flow, "flow")), lifetime.ApplicationStopping)));
        contracts.MapGet("/file", async (string? flow, string? previewed, HttpContext context, CallerTeamSpace caller, DownloadTrafficContractUseCase download, CancellationToken cancellation) =>
        {
            var file = await download.DownloadAsync(new DownloadTrafficContractQuery(caller.Of(context), Required(flow, "flow"), Required(previewed, "previewed")), cancellation);
            return Attachment(context, file.Name, file.Content);
        });
        return api;
    }

    /// <summary>A YAML file to download, named.</summary>
    internal static IResult Attachment(HttpContext context, string name, string content)
    {
        context.Response.Headers.ContentDisposition = "attachment; filename=\"" + name + "\"";
        return Results.Text(content, Yaml);
    }

    /// <summary>A parameter the request must name: a bare 400 without it, as JAX-RS answers its <c>BadRequestException</c>.</summary>
    internal static string Required(string? value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new MalformedRequestException(name + " is required") : value;
}

/// <summary>
/// The preview of a contract from traffic: the contract, its file name, the digest its download names, its checks and the id
/// of the contract it proposed to the team space (<c>null</c> when it proposed none, FR-107).
/// </summary>
internal sealed record TrafficContractPreviewView(TrafficContractPreviewView.ConsolidatedContractView Contract, string File, string Digest, DeliveryVerdict Checks,
    string? Proposal)
{
    /// <summary>The contract consolidated from a flow.</summary>
    internal sealed record ConsolidatedContractView(
        string Flow,
        IReadOnlyList<string> Algorithms,
        IReadOnlyList<ConsolidatedContractViewModel.OperationView> Operations,
        IReadOnlyList<ConsolidatedContractViewModel.PatternToConfirmView> ToConfirm,
        int LeftOut,
        IReadOnlyList<ConsolidatedContractViewModel.UnreadView> Unread,
        string Document);

    public static TrafficContractPreviewView Of(TrafficContractPreview preview)
    {
        var contract = preview.Contract;
        return new TrafficContractPreviewView(
            new ConsolidatedContractView(contract.Flow, contract.Algorithms, contract.Operations, contract.ToConfirm, contract.LeftOut, contract.Unread, contract.Document),
            preview.File, preview.Digest, preview.Checks, preview.Proposal);
    }
}
