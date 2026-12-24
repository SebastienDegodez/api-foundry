using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Traffic;

/// <summary>
/// Imports a HAR file a person of the team space dropped, as traffic of that team space (E2.17), when they may change its
/// traffic (<see cref="TrafficChangeMissingException"/> otherwise, A2.2): the calls of the HAR
/// file are read as exchanges of the same model as an OTLP export (E2.2); a credential header its author did not mask
/// refuses the whole file with <see cref="HarCarriesCredentialsException"/>, and so does a credential query parameter,
/// those the team space's contracts declare as API keys included, nothing of it kept (§11 Données); a contract source
/// that does not answer refuses it with <see cref="ContractSourcesUnreachableException"/> from <see cref="IHarImportSources"/>;
/// the calls to the hosts the team space's contracts are served at are appended to that team space's log alone, without
/// their credential headers and query parameters, and what its retention no longer keeps is forgotten (H3); the others
/// are ignored and counted.
/// </summary>
public sealed class ImportHarFileUseCase(IRecordingReaderGateway reader, IHarImportSources sources, ITrafficSettings settings, IExchangeLog log, TimeProvider clock)
{
    /// <summary>Imports the file these bytes hold: the entry point bounds them.</summary>
    public async ValueTask<HarImportReport> ImportAsync(TeamSpaceId teamSpaceId, ReadOnlyMemory<byte> file, CancellationToken cancellationToken)
    {
        sources.User().RequireTrafficChange(teamSpaceId);
        var recording = await reader.RecordingAsync(file, cancellationToken);
        var served = await sources.ServedToAsync(teamSpaceId, cancellationToken);
        var exposed = recording.ExposedCredentials(served);
        if (exposed.Any)
        {
            throw new HarCarriesCredentialsException(exposed.Headers, exposed.QueryParameters);
        }

        var imported = recording.Within(served);
        if (imported.Any)
        {
            await KeepAsync(teamSpaceId, imported, cancellationToken);
        }

        return new HarImportReport(imported.Exchanges.Count, imported.Ignored.Count, imported.Exchanges.IncompleteCount);
    }

    private async ValueTask KeepAsync(TeamSpaceId teamSpace, RecordingImport imported, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await log.AppendAsync(teamSpace, new ReceivedTraffic(now, imported.Reception()), cancellationToken);
        var teamSettings = await settings.SettingsOfAsync(teamSpace, cancellationToken);
        await log.ForgetBeforeAsync(teamSpace, teamSettings.Retention.OldestKept(now), cancellationToken);
    }
}
