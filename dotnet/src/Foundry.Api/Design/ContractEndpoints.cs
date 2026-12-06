using Foundry.Api.Shared;
using Microsoft.AspNetCore.Mvc;
using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Design;

/// <summary>
/// The input contracts of a generation (E1.1, E1.11): an uploaded contract file, multipart field <c>contract</c>
/// (<c>POST /api/contracts</c>), and an API Microcks has imported (<c>GET /api/microcks/apis/{name}/{version}</c>), each
/// shown as its API, version and operations; a contract that is not REST is refused. Translates the request into the use
/// cases' inputs; the rules live in Test design.
/// </summary>
internal static class ContractEndpoints
{
    /// <summary>The largest contract upload, the 10 MB request body Quarkus took by default: past it the request is 413.</summary>
    private const long LargestUpload = 10 * 1024 * 1024;

    public static RouteGroupBuilder MapContracts(this RouteGroupBuilder api)
    {
        // The form is read in the handler (no form binding, hence no antiforgery); another body is answered 415.
        api.MapPost("/contracts", async (HttpRequest request, InspectContractUseCase inspect, CancellationToken cancellation) =>
                request.HasFormContentType
                    ? Results.Ok(ContractView.Of(inspect.Inspect(new InspectContractQuery(await ContractUpload.DocumentAsync(request, cancellation)))))
                    : Results.StatusCode(StatusCodes.Status415UnsupportedMediaType))
            .WithMetadata(new RequestSizeLimitAttribute(LargestUpload), new RequestFormLimitsAttribute { MultipartBodyLengthLimit = LargestUpload });
        api.MapGet("/microcks/apis/{name}/{version}", (string name, string version, RetrieveImportedContractUseCase retrieve, InspectContractUseCase inspect) =>
            ContractView.Of(inspect.Inspect(new InspectContractQuery(retrieve.Retrieve(ApiIdentity.Of(name, version))))));
        return api;
    }
}
