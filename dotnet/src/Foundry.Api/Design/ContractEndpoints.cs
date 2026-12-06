using Foundry.Api.Shared;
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
    public static RouteGroupBuilder MapContracts(this RouteGroupBuilder api)
    {
        // A bearer-token API: no cookie signs the request in, so no cross-site form can forge it.
        api.MapPost("/contracts", async (IFormFile? contract, InspectContractUseCase inspect, CancellationToken cancellation) =>
            ContractView.Of(inspect.Inspect(new InspectContractQuery(await ContractUpload.DocumentAsync(contract, cancellation)))))
            .DisableAntiforgery();
        api.MapGet("/microcks/apis/{name}/{version}", (string name, string version, RetrieveImportedContractUseCase retrieve, InspectContractUseCase inspect) =>
            ContractView.Of(inspect.Inspect(new InspectContractQuery(retrieve.Retrieve(ApiIdentity.Of(name, version))))));
        return api;
    }
}
