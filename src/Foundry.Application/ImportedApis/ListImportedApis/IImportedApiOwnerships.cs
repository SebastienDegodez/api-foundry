namespace Foundry.Application.ImportedApis;

/// <summary>
/// Port: the APIs Microcks has imported, with their owner and labels, as Test design publishes them. Read-only; the
/// adapter translates the published records. Refused with <see cref="ImportedApisUnavailableException"/> when Microcks
/// does not answer.
/// </summary>
public interface IImportedApiOwnerships
{
    /// <summary>The REST APIs, and those of events when <paramref name="kinds"/> asks for them.</summary>
    ValueTask<IReadOnlyList<ImportedApiOwnership>> ImportedAsync(ImportedApiKinds kinds, CancellationToken cancellationToken);
}
