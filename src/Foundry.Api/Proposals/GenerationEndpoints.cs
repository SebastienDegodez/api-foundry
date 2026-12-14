using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Microsoft.Extensions.Primitives;

namespace Foundry.Api.Proposals;

/// <summary>
/// The generations that submit a proposal (E1.1, E1.3, E1.5), each answering 201 with the proposal at
/// <c>/api/proposals/&lt;id&gt;</c>: from an uploaded contract (<c>POST /api/proposals</c>), from <c>.feature</c> files and a
/// contract uploaded or imported in Microcks (<c>/scenarios</c>), from a contract file on a branch of a repository
/// (<c>/repository</c>) and from an API Microcks imported (<c>/microcks</c>). Each reads a form (multipart, or URL encoded
/// where the route accepts it); another body is answered 415.
/// </summary>
internal static class GenerationEndpoints
{
    public static RouteGroupBuilder MapProposalGeneration(this RouteGroupBuilder proposals)
    {
        proposals.MapPost("", async (HttpContext context, CallerTeamSpace caller, ProposeContractExamplesUseCase propose, SubmitProposalUseCase submit, RetrieveProposalUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            if (await MultipartFormOf(context.Request) is not { } form)
            {
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            }

            var asking = ProposalCaller.Of(context, caller);
            var id = NewProposalId();
            var draft = await propose.HandleAsync(
                new GenerateExamplesQuery(id, asking.TeamSpace, await ContractUpload.DocumentAsync(form.Files.GetFile("contract"), context.RequestAborted), Techniques(form), Regeneration(form)),
                lifetime.ApplicationStopping);
            await submit.HandleAsync(draft.Submission, lifetime.ApplicationStopping);
            return Created(id, await ProposalEndpoints.Review(retrieve, new ProposalId(id), asking, context.RequestAborted));
        });
        proposals.MapPost("/scenarios", async (HttpContext context, CallerTeamSpace caller, RetrieveChangeableImportedContractUseCase imported,
            ProposeScenarioExamplesUseCase propose, SubmitProposalUseCase submit, TraceScenariosUseCase trace, RetrieveProposalUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            if (await MultipartFormOf(context.Request) is not { } form)
            {
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            }

            var asking = ProposalCaller.Of(context, caller);
            var id = NewProposalId();
            var contract = await ScenarioContracts.ToChangeAsync(form, asking.TeamSpace, imported, context.RequestAborted);
            var features = await ScenarioUploads.DocumentsAsync(form.Files.GetFiles("features"), [.. form["featurePaths"].Select(path => path ?? string.Empty)], context.RequestAborted);
            var draft = await propose.HandleAsync(new GenerateExamplesFromScenariosQuery(id, asking.TeamSpace, contract, [.. features]), lifetime.ApplicationStopping);
            await submit.HandleAsync(draft.Submission, lifetime.ApplicationStopping);
            var coverage = await trace.TraceAsync(new TraceScenariosQuery(asking.TeamSpace, contract, [.. features]), context.RequestAborted);
            return Created(id, new ScenarioProposalView(await ProposalEndpoints.Review(retrieve, new ProposalId(id), asking, context.RequestAborted), ScenarioProposalView.ScenarioCoverageView.Of(coverage)));
        });
        proposals.MapPost("/repository", async (HttpContext context, CallerTeamSpace caller, ProposeRepositoryContractExamplesUseCase propose, SubmitProposalUseCase submit, RetrieveProposalUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            if (await FormOf(context.Request) is not { } form)
            {
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            }

            var asking = ProposalCaller.Of(context, caller);
            var id = NewProposalId();
            var forge = StringValues.IsNullOrEmpty(form["forge"]) ? "github" : form["forge"].ToString();
            var draft = await propose.HandleAsync(
                new ProposeRepositoryContractExamplesQuery(id, asking.TeamSpace,
                    ContractLocation.Of(Forge.Named(forge), Field(form, "repository")!, Field(form, "branch")!, Field(form, "path")!), [.. Techniques(form)], Regeneration(form)),
                lifetime.ApplicationStopping);
            await submit.HandleAsync(draft.Submission, lifetime.ApplicationStopping);
            return Created(id, await ProposalEndpoints.Review(retrieve, new ProposalId(id), asking, context.RequestAborted));
        });
        proposals.MapPost("/microcks", async (HttpContext context, CallerTeamSpace caller, ProposeImportedApiExamplesUseCase propose, SubmitProposalUseCase submit, RetrieveProposalUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            if (await FormOf(context.Request) is not { } form)
            {
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            }

            var asking = ProposalCaller.Of(context, caller);
            var id = NewProposalId();
            var draft = await propose.HandleAsync(
                new ProposeImportedApiExamplesQuery(id, asking.TeamSpace, ApiIdentity.Of(Field(form, "name")!, Field(form, "version")!), [.. Techniques(form)], Regeneration(form)),
                lifetime.ApplicationStopping);
            await submit.HandleAsync(draft.Submission, lifetime.ApplicationStopping);
            return Created(id, await ProposalEndpoints.Review(retrieve, new ProposalId(id), asking, context.RequestAborted));
        });
        return proposals;
    }

    private static string NewProposalId() => Guid.NewGuid().ToString();

    private static Microsoft.AspNetCore.Http.HttpResults.Created<T> Created<T>(string id, T view) => TypedResults.Created("/api/proposals/" + id, view);

    /// <summary>The form of the request, multipart or URL-encoded (the repository and Microcks generations).</summary>
    private static async Task<IFormCollection?> FormOf(HttpRequest request) =>
        request.HasFormContentType ? await request.ReadFormAsync(request.HttpContext.RequestAborted) : null;

    /// <summary>The multipart form of an upload (contract, features); a URL-encoded body is none.</summary>
    private static async Task<IFormCollection?> MultipartFormOf(HttpRequest request) =>
        request.HasFormContentType && request.ContentType!.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase)
            ? await request.ReadFormAsync(request.HttpContext.RequestAborted)
            : null;

    private static string? Field(IFormCollection form, string name) => form.TryGetValue(name, out var value) ? value.ToString() : null;

    private static List<Technique> Techniques(IFormCollection form) => [.. form["technique"].Select(text => Technique.WithText(text ?? string.Empty))];

    private static AiRegeneration Regeneration(IFormCollection form) =>
        bool.TryParse(form["regenerateAi"].ToString(), out var regenerate) && regenerate ? AiRegeneration.Requested : AiRegeneration.NotRequested;
}
