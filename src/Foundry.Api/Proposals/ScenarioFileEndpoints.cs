using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Design;
using Foundry.Application.Shared.Design;

namespace Foundry.Api.Proposals;

/// <summary>
/// Step 2 of Generate (PRD §19 Générer zone 5, E1.3): one attached feature file (<c>feature</c>, named by
/// <c>featurePath</c>, else its file name) checked against the chosen contract, an uploaded file (<c>contract</c>) or an API
/// Microcks imported (<c>name</c>, <c>version</c>), before it is sent with a generation
/// (<c>POST /api/proposals/scenarios/check</c>). Refused, each naming the file: more bytes than four times the longest file
/// allows (<c>ScenarioFileTooLong</c>, 413), not UTF-8 text (<c>ScenarioFileNotText</c>, 422), blank or holding no scenario
/// (<c>ScenarioFileWithoutScenario</c>, 422); no file is a bad request (<c>ScenarioFileMissing</c>, 400). Stores nothing.
/// </summary>
internal static class ScenarioFileEndpoints
{
    public static RouteGroupBuilder MapScenarioFileCheck(this RouteGroupBuilder proposals)
    {
        proposals.MapPost("/scenarios/check", async (HttpContext context, CallerTeamSpace caller, RetrieveImportedContractUseCase imported, CheckScenarioFileUseCase check) =>
        {
            if (await MultipartUpload.FormOf(context.Request) is not { } form)
            {
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            }

            var feature = await ScenarioUploads.DocumentAsync(form.Files.GetFile("feature"), form.Field("featurePath"), context.RequestAborted);
            var teamSpace = caller.Of(context);
            var contract = await ScenarioContracts.ToReadAsync(form, imported, context.RequestAborted);
            var summary = await check.CheckAsync(new CheckScenarioFileQuery(teamSpace, contract, feature), context.RequestAborted);
            return Results.Ok(new ScenarioFileView(summary.Path, summary.Scenarios, summary.LinkedOperations));
        }).WithUploadLimits();
        return proposals;
    }
}

/// <summary>A feature file checked at step 2 of Generate: its path, its scenarios and the operations of the contract they link to.</summary>
internal sealed record ScenarioFileView(string Path, int Scenarios, int LinkedOperations);
