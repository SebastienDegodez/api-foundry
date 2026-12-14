using Foundry.Application.Shared.Design;

namespace Foundry.Application.ImportedApis;

/// <summary>
/// Lists every REST API Microcks has imported, each with its owner and labels, since every team reads every API (API
/// ownership rule), or refuses with <see cref="MicrocksUnavailableException"/> when it does not answer (E1.1).
/// </summary>
public sealed class ListImportedApisUseCase(IOwnedApis ownership)
{
    public async ValueTask<ImportedApisViewModel> ListAsync(CancellationToken cancellationToken) => new(await ownership.ImportedAsync(cancellationToken));
}
