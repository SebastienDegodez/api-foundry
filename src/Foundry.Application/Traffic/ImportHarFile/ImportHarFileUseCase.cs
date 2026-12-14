using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Traffic;

/// <summary>
/// Imports a HAR file a person of the team space dropped, as traffic of that team space (E2.17): the calls of the HAR
/// file are read as exchanges of the same model as an OTLP export (E2.2); a credential header its author did not mask
/// refuses the whole file with <see cref="HarCarriesCredentialsException"/>, and so does a credential query parameter,
/// those the team space's contracts declare as API keys included, nothing of it kept (§11 Données); a contract source
/// that does not answer refuses it with <see cref="ContractSourcesUnreachableException"/> from <see cref="IApiHosts"/>;
/// the calls to the hosts the team space's contracts are served at are appended to that team space's log alone, without
/// their credential headers and query parameters, and what its retention no longer keeps is forgotten (H3); the others
/// are ignored and counted.
/// </summary>
public sealed class ImportHarFileUseCase(IRecordingReaderGateway reader, IApiHosts hosts, ITeamTrafficSettingsGateway settings, IExchangeLog log, TimeProvider clock)
{
    /// <summary>Imports the file these bytes hold: the entry point bounds them.</summary>
    public HarImportReport Import(TeamSpaceId teamSpaceId, ReadOnlyMemory<byte> file)
    {
        var recording = reader.Recording(file);
        var served = hosts.ServedTo(teamSpaceId);
        var exposed = recording.ExposedCredentials(served);
        if (exposed.Any)
        {
            throw new HarCarriesCredentialsException(exposed.Headers, exposed.QueryParameters);
        }

        var imported = recording.Within(served);
        if (imported.Any)
        {
            Keep(teamSpaceId, imported);
        }

        return new HarImportReport(imported.Exchanges.Count, imported.Ignored.Count, imported.Exchanges.IncompleteCount);
    }

    private void Keep(TeamSpaceId teamSpace, RecordingImport imported)
    {
        var now = clock.GetUtcNow();
        log.Append(teamSpace, new ReceivedTraffic(now, imported.Reception()));
        log.ForgetBefore(teamSpace, settings.SettingsOf(teamSpace).Retention.OldestKept(now));
    }
}
