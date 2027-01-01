using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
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
        proposals.MapPost("", async (HttpContext context, CallerTeamSpace caller, FillExampleGapsUseCase fill, ProposeContractExamplesUseCase propose, SubmitProposalUseCase submit, RetrieveProposalUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            var form = await MultipartUpload.FormOf(context.Request);
            var asking = ProposalCaller.Of(context, caller);
            var id = NewProposalId();
            var contract = await ContractUpload.DocumentAsync(form.Files.GetFile("contract"), context.RequestAborted);
            await fill.HandleAsync(
                new FillExampleGapsCommand(new ProposalId(id), asking.TeamSpace, new ExampleGapSource.Upload(contract), Techniques(form), Regeneration(form)),
                lifetime.ApplicationStopping);
            var draft = await propose.HandleAsync(new GenerateExamplesQuery(id, asking.TeamSpace, contract, Techniques(form)), context.RequestAborted);
            await submit.HandleAsync(draft.ToSubmission(), lifetime.ApplicationStopping);
            return Created(id, await ProposalEndpoints.Review(retrieve, new ProposalId(id), asking, context.RequestAborted));
        }).TakesAnIdempotencyKey();
        proposals.MapPost("/scenarios", async (HttpContext context, CallerTeamSpace caller, RetrieveChangeableImportedContractUseCase imported,
            ProposeScenarioExamplesUseCase propose, [AsParameters] SubmittedProposal proposal, TraceScenariosUseCase trace, IHostApplicationLifetime lifetime) =>
        {
            var form = await MultipartUpload.FormOf(context.Request);
            var asking = ProposalCaller.Of(context, caller);
            var id = NewProposalId();
            var contract = await ScenarioContracts.ToChangeAsync(form, asking.TeamSpace, imported, context.RequestAborted);
            var features = await ScenarioUploads.DocumentsAsync(form.Files.GetFiles("features"), ScenarioUploads.Paths(form), context.RequestAborted);
            var draft = await propose.HandleAsync(new GenerateExamplesFromScenariosQuery(id, asking.TeamSpace, contract, [.. features]), context.RequestAborted);
            await proposal.Submit.HandleAsync(draft.ToSubmission(), lifetime.ApplicationStopping);
            var coverage = await trace.TraceAsync(new TraceScenariosQuery(asking.TeamSpace, contract, [.. features]), context.RequestAborted);
            return Created(id, new ScenarioProposalView(await ProposalEndpoints.Review(proposal.Retrieve, new ProposalId(id), asking, context.RequestAborted), ScenarioProposalView.ScenarioCoverageView.Of(coverage)));
        }).TakesAnIdempotencyKey();
        proposals.MapPost("/repository", async (HttpContext context, CallerTeamSpace caller, FillExampleGapsUseCase fill, ProposeRepositoryContractExamplesUseCase propose, SubmitProposalUseCase submit, RetrieveProposalUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            var form = await MultipartUpload.AnyFormOf(context.Request);
            var asking = ProposalCaller.Of(context, caller);
            var id = NewProposalId();
            var forge = StringValues.IsNullOrEmpty(form["forge"]) ? "github" : form["forge"].ToString();
            var location = ContractLocation.Of(Forge.Named(forge), MalformedRequestException.Required(Field(form, "repository"), "repository"),
                MalformedRequestException.Required(Field(form, "branch"), "branch"), MalformedRequestException.Required(Field(form, "path"), "path"));
            await fill.HandleAsync(
                new FillExampleGapsCommand(new ProposalId(id), asking.TeamSpace, new ExampleGapSource.Repository(location), Techniques(form), Regeneration(form)),
                lifetime.ApplicationStopping);
            var draft = await propose.HandleAsync(new ProposeRepositoryContractExamplesQuery(id, asking.TeamSpace, location, [.. Techniques(form)]), context.RequestAborted);
            await submit.HandleAsync(draft.ToSubmission(), lifetime.ApplicationStopping);
            return Created(id, await ProposalEndpoints.Review(retrieve, new ProposalId(id), asking, context.RequestAborted));
        }).TakesAnIdempotencyKey();
        proposals.MapPost("/microcks", async (HttpContext context, CallerTeamSpace caller, FillExampleGapsUseCase fill, ProposeImportedApiExamplesUseCase propose, SubmitProposalUseCase submit, RetrieveProposalUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            var form = await MultipartUpload.AnyFormOf(context.Request);
            var asking = ProposalCaller.Of(context, caller);
            var id = NewProposalId();
            var api = ApiIdentity.Of(MalformedRequestException.Required(Field(form, "name"), "name"), MalformedRequestException.Required(Field(form, "version"), "version"));
            await fill.HandleAsync(
                new FillExampleGapsCommand(new ProposalId(id), asking.TeamSpace, new ExampleGapSource.ImportedApi(api), Techniques(form), Regeneration(form)),
                lifetime.ApplicationStopping);
            var draft = await propose.HandleAsync(new ProposeImportedApiExamplesQuery(id, asking.TeamSpace, api, [.. Techniques(form)]), context.RequestAborted);
            await submit.HandleAsync(draft.ToSubmission(), lifetime.ApplicationStopping);
            return Created(id, await ProposalEndpoints.Review(retrieve, new ProposalId(id), asking, context.RequestAborted));
        }).TakesAnIdempotencyKey();
        return proposals;
    }

    private static string NewProposalId() => Guid.NewGuid().ToString();

    private static Microsoft.AspNetCore.Http.HttpResults.Created<T> Created<T>(string id, T view) => TypedResults.Created("/api/proposals/" + id, view);

    private static string? Field(IFormCollection form, string name) => form.TryGetValue(name, out var value) ? value.ToString() : null;

    private static List<Technique> Techniques(IFormCollection form) => [.. form["technique"].OfType<string>().Select(Technique.WithText)];

    private static AiRegeneration Regeneration(IFormCollection form) =>
        MalformedRequestException.Flag(Field(form, "regenerateAi"), "regenerateAi") ? AiRegeneration.Requested : AiRegeneration.NotRequested;
}

/// <summary>The submission of a drafted proposal and the reading of it as reviewed.</summary>
internal sealed record SubmittedProposal(SubmitProposalUseCase Submit, RetrieveProposalUseCase Retrieve);
