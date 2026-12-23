using Foundry.Api.Proposals;
using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Api.Traffic;
using Foundry.Application.Proposal;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Workflows;

/// <summary>
/// The Arazzo workflows built from the Gherkin scenarios of the caller's team space (E3.1 to E3.4; Workflows screen, « Build
/// from Gherkin »): previewed with the checks of E1.10 (<c>POST /api/workflows/scenarios</c>), then downloaded with the
/// digest of that preview, rebuilt from the same uploads, so that a workflow that changed since is never delivered
/// (<c>/file</c>, adding <c>workflow</c> and <c>previewed</c>). Multipart <c>contract</c>, <c>features</c> and
/// <c>featurePaths</c> (the repository path of each feature, at the same rank). A feature file that is not UTF-8 text is
/// counted <c>feature</c>, unread. <c>/contract</c> takes the same uploads and <c>previewed</c>: the contract with the links
/// deduced from traffic added, as previewed (E3.7). Translates the request into the use cases' inputs.
/// </summary>
internal static class ScenarioWorkflowEndpoints
{
    private const string Feature = "feature";

    public static RouteGroupBuilder MapScenarioWorkflows(this RouteGroupBuilder api)
    {
        var workflows = api.MapGroup("/workflows/scenarios");
        workflows.MapPost("", async (HttpContext context, CallerTeamSpace caller, PreviewScenarioWorkflowsUseCase preview) =>
        {
            if (await MultipartUpload.FormOf(context.Request) is not { } form)
            {
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            }

            var read = await Features(form, context.RequestAborted);
            var teamSpace = caller.Of(context);
            var contract = await ContractUpload.DocumentAsync(form.Files.GetFile("contract"), context.RequestAborted);
            var previewed = await preview.PreviewAsync(new PreviewScenarioWorkflowsQuery(teamSpace, contract, [.. read.Documents]), context.RequestAborted);
            return Results.Ok(previewed with
            {
                Workflows = previewed.Workflows with { Unread = Unread(previewed.Workflows.Unread, read.Unread) },
            });
        }).WithUploadLimits().LeavesTheWorkingSpace();
        workflows.MapPost("/file", async (HttpContext context, CallerTeamSpace caller, DownloadScenarioWorkflowUseCase download) =>
        {
            if (await MultipartUpload.FormOf(context.Request) is not { } form)
            {
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            }

            var teamSpace = caller.Of(context);
            var contract = await ContractUpload.DocumentAsync(form.Files.GetFile("contract"), context.RequestAborted);
            var features = (await Features(form, context.RequestAborted)).Documents;
            var file = await download.DownloadAsync(new DownloadScenarioWorkflowQuery(teamSpace, contract, [.. features],
                TrafficContractEndpoints.Required(form.Field("workflow"), "workflow"), TrafficContractEndpoints.Required(form.Field("previewed"), "previewed")), context.RequestAborted);
            return TrafficContractEndpoints.Attachment(context, file.Name, file.Content);
        }).WithUploadLimits().LeavesTheWorkingSpace();
        workflows.MapPost("/contract", async (HttpContext context, CallerTeamSpace caller, DownloadContractLinksUseCase download) =>
        {
            if (await MultipartUpload.FormOf(context.Request) is not { } form)
            {
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            }

            var teamSpace = caller.Of(context);
            var contract = await ContractUpload.DocumentAsync(form.Files.GetFile("contract"), context.RequestAborted);
            var features = (await Features(form, context.RequestAborted)).Documents;
            var file = await download.DownloadAsync(new DownloadContractLinksQuery(teamSpace, contract, [.. features],
                TrafficContractEndpoints.Required(form.Field("previewed"), "previewed")), context.RequestAborted);
            return TrafficContractEndpoints.Attachment(context, file.Name, file.Content);
        }).WithUploadLimits().LeavesTheWorkingSpace();
        return api;
    }

    private static Task<FeatureUploads> Features(IFormCollection form, CancellationToken cancellation) =>
        ScenarioUploads.ReadAsync(form.Files.GetFiles("features"), ScenarioUploads.Paths(form), cancellation);

    /// <summary>The feature files not read here added to those the use case counted, first; the other kinds after.</summary>
    private static ValueList<ScenarioWorkflows.UnreadView> Unread(ValueList<ScenarioWorkflows.UnreadView> counted, int unreadFiles)
    {
        var features = unreadFiles + counted.Where(unread => unread.Kind == Feature).Sum(unread => unread.Count);
        return [.. new[] { new ScenarioWorkflows.UnreadView(Feature, features) }.Where(unread => unread.Count > 0)
            .Concat(counted.Where(unread => unread.Kind != Feature))];
    }
}
