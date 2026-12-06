using Foundry.Api.Security;
using Microsoft.AspNetCore.Mvc;
using Foundry.Api.Shared;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;

namespace Foundry.Api.Traffic;

/// <summary>
/// The Arazzo workflows built from the journeys the caller's team space's traffic correlates (E3.1, §14 H9; Workflows
/// screen, « Build from traffic » and zone 4): previewed with the checks of E1.10 (<c>POST /api/workflows/traffic</c>),
/// then downloaded with the digest of that preview, rebuilt from the same inputs (<c>POST /api/workflows/traffic/file</c>).
/// Multipart <c>contract</c>, <c>header</c> (the correlation header, the default when blank) and <c>traceFallback</c>
/// (<c>true</c> unless <c>false</c>); the download adds <c>workflow</c> (the workflow's id) and <c>previewed</c>. Translates
/// the request into the use cases' inputs; the rules live in Test design and Proposal and decision.
/// </summary>
internal static class TrafficWorkflowEndpoints
{
    /// <summary>The largest upload, the 10 MB request body Quarkus took by default: past it the request is 413.</summary>
    private const long LargestUpload = 10 * 1024 * 1024;

    public static RouteGroupBuilder MapTrafficWorkflows(this RouteGroupBuilder api)
    {
        var workflows = api.MapGroup("/workflows/traffic");
        workflows.MapPost("", async (HttpContext context, CallerTeamSpace caller, PreviewTrafficWorkflowsUseCase preview) =>
        {
            if (await MultipartFormOf(context.Request) is not { } form)
            {
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            }

            var contract = await ContractUpload.DocumentAsync(form.Files.GetFile("contract"), context.RequestAborted);
            return Results.Ok(preview.Preview(new PreviewTrafficWorkflowsQuery(caller.Of(context), contract, Correlation(form))));
        }).WithMetadata(new RequestSizeLimitAttribute(LargestUpload), new RequestFormLimitsAttribute { MultipartBodyLengthLimit = LargestUpload });
        workflows.MapPost("/file", async (HttpContext context, CallerTeamSpace caller, DownloadTrafficWorkflowUseCase download) =>
        {
            if (await MultipartFormOf(context.Request) is not { } form)
            {
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            }

            var contract = await ContractUpload.DocumentAsync(form.Files.GetFile("contract"), context.RequestAborted);
            var file = download.Download(new DownloadTrafficWorkflowQuery(caller.Of(context), contract, Correlation(form),
                TrafficContractEndpoints.Required(Field(form, "workflow"), "workflow"), TrafficContractEndpoints.Required(Field(form, "previewed"), "previewed")));
            return TrafficContractEndpoints.Attachment(context, file.Name, file.Content);
        }).WithMetadata(new RequestSizeLimitAttribute(LargestUpload), new RequestFormLimitsAttribute { MultipartBodyLengthLimit = LargestUpload });
        return api;
    }

    private static CorrelationView Correlation(IFormCollection form) =>
        new(Field(form, "header") ?? string.Empty, !string.Equals("false", Field(form, "traceFallback"), StringComparison.OrdinalIgnoreCase));

    private static string? Field(IFormCollection form, string name) => form.TryGetValue(name, out var value) ? value.ToString() : null;

    /// <summary>The multipart form of an upload, as Java consumes it; any other body is none (415). Past its limit, 413.</summary>
    private static async Task<IFormCollection?> MultipartFormOf(HttpRequest request)
    {
        if (!request.HasFormContentType || !request.ContentType!.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            return await request.ReadFormAsync(request.HttpContext.RequestAborted);
        }
        catch (InvalidDataException tooLarge)
        {
            throw new BadHttpRequestException("the upload is larger than its limit", StatusCodes.Status413PayloadTooLarge, tooLarge);
        }
    }
}
