namespace Foundry.Application.ImportedApis;

/// <summary>
/// Port: every REST API Microcks has imported, with its owner and labels, as Test design publishes them. Read-only; the
/// adapter translates the published records. Refused with <see cref="ImportedApisUnavailableException"/> when Microcks
/// does not answer.
/// </summary>
public interface IImportedApiOwnerships
{
    ValueTask<IReadOnlyList<ImportedApiOwnership>> ImportedAsync(CancellationToken cancellationToken);
}
