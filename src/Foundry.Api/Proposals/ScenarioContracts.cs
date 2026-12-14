using Foundry.Api.Shared;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Proposals;

/// <summary>
/// The contract of a generation from scenarios, or of the check of one feature file (E1.1, E1.3): the uploaded file in the
/// multipart field <c>contract</c>, else the API Microcks imported, named by the fields <c>name</c> and <c>version</c>
/// (<c>ImportedApiNotFound</c> when Microcks holds none); <c>ContractFileMissing</c> when the request names neither.
/// </summary>
internal static class ScenarioContracts
{
    /// <summary>The contract a team space reads: the check of a feature file.</summary>
    public static async Task<ContractDocument> ToReadAsync(IFormCollection form, RetrieveImportedContractUseCase imported, CancellationToken cancellation) =>
        Imported(form) is { } api ? await imported.RetrieveAsync(api, cancellation) : await ContractUpload.DocumentAsync(form.Files.GetFile("contract"), cancellation);

    /// <summary>The contract a team space proposes to change: a generation, once the API's owner admits the team.</summary>
    public static async Task<ContractDocument> ToChangeAsync(IFormCollection form, TeamSpaceId team, RetrieveChangeableImportedContractUseCase imported, CancellationToken cancellation) =>
        Imported(form) is { } api ? await imported.RetrieveAsync(team, api, cancellation) : await ContractUpload.DocumentAsync(form.Files.GetFile("contract"), cancellation);

    /// <summary>The imported API the request names, when it uploads no contract and names both <c>name</c> and <c>version</c>.</summary>
    private static ApiIdentity? Imported(IFormCollection form) =>
        form.Files.GetFile("contract") is null && Field(form, "name") is { } name && Field(form, "version") is { } version
            ? ApiIdentity.Of(name, version)
            : null;

    private static string? Field(IFormCollection form, string name) =>
        form.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value.ToString()) ? value.ToString() : null;
}
