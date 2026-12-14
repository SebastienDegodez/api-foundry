using Foundry.Api.Proposals;
using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Api.Workflows;

/// <summary>
/// The examples of the steps of an existing Arazzo document of the caller's team space (E3.8; Workflows screen, « Complete
/// the examples »): multipart <c>contract</c> and <c>arazzo</c> (<c>POST /api/workflows/arazzo-examples</c>). Answers
/// <c>201</c> with what each step was given and the proposal of the new examples when one is submitted, <c>200</c> with what
/// each step was given when none is new. Translates the request into the use case's input; the rules live in Test design.
/// </summary>
internal static class ArazzoExamplesEndpoints
{
    public static RouteGroupBuilder MapArazzoExamples(this RouteGroupBuilder api)
    {
        api.MapPost("/workflows/arazzo-examples", async (HttpContext context, CallerTeamSpace caller, GenerateArazzoExamplesUseCase generate,
            SubmitProposalUseCase submit, ReadArazzoExamplesUseCase read, RetrieveProposalUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            if (await MultipartUpload.FormOf(context.Request) is not { } form)
            {
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            }

            var asking = ProposalCaller.Of(context, caller);
            var id = new ProposalId(Guid.NewGuid().ToString());
            var contract = await ContractUpload.DocumentAsync(form.Files.GetFile("contract"), context.RequestAborted);
            var arazzo = await ArazzoUpload.DocumentAsync(form.Files.GetFile("arazzo"), context.RequestAborted);
            if (await generate.GenerateAsync(new GenerateArazzoExamplesQuery(id, asking.TeamSpace, contract, arazzo), lifetime.ApplicationStopping) is { } draft)
            {
                await submit.HandleAsync(draft.Submission, lifetime.ApplicationStopping);
            }

            var examples = await read.HandleAsync(new ReadArazzoExamplesQuery(asking.TeamSpace, contract, arazzo), context.RequestAborted);
            var submitted = await Submitted(retrieve, id, asking, context.RequestAborted);
            return submitted is null
                ? Results.Ok(new ArazzoExamplesView(examples with { Submitted = false }, null))
                : Results.Created("/api/proposals/" + id.Value, new ArazzoExamplesView(examples with { Submitted = true }, submitted));
        }).WithUploadLimits();
        return api;
    }

    /// <summary>
    /// The proposal the endpoint submitted, none when the generation drafted none: the proposal it would have written is looked
    /// up under the identifier it was given.
    /// </summary>
    private static async Task<ProposalView?> Submitted(RetrieveProposalUseCase retrieve, ProposalId id, ProposalCaller asking, CancellationToken cancellationToken)
    {
        try
        {
            return await ProposalEndpoints.Review(retrieve, id, asking, cancellationToken);
        }
        catch (ProposalNotFoundException)
        {
            return null;
        }
    }
}

/// <summary>
/// The examples given to the steps of an existing Arazzo: what each step was given and the proposal of the new examples under
/// review, none when every step reused an example of the contract or was flagged.
/// </summary>
internal sealed record ArazzoExamplesView(ArazzoExamplesViewModel Examples, ProposalView? Proposal);
