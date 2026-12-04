package io.github.qa.foundry.application.traffic.command;

import io.github.qa.foundry.application.traffic.port.ApiHosts;
import io.github.qa.foundry.application.traffic.port.ExchangeLog;
import io.github.qa.foundry.application.traffic.port.RecordingReader;
import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;
import io.github.qa.foundry.application.traffic.port.TrafficClock;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.ExposedCredentials;
import io.github.qa.foundry.domain.traffic.ReceivedTraffic;
import io.github.qa.foundry.domain.traffic.Recording;
import io.github.qa.foundry.domain.traffic.RecordingImport;
import io.github.qa.foundry.domain.traffic.ServedHosts;
import java.time.Instant;

/**
 * Handles {@link ImportHarFile} (E2.17): the calls of the HAR file are read as
 * exchanges of the same model as an OTLP export (E2.2); a credential header its
 * author did not mask refuses the whole file with
 * {@link HarCarriesCredentials}, and so does a credential query parameter,
 * those the team space's contracts declare as API keys included, nothing of it
 * kept (§11 Données); a contract source that does not answer refuses it with
 * {@code ContractSourcesUnreachable} from {@link ApiHosts}; the calls to the
 * hosts the team space's contracts are served at are appended to that team
 * space's log alone, without their credential headers and query parameters, and
 * what its retention no longer keeps is forgotten (H3); the others are ignored
 * and counted.
 */
public final class ImportHarFileHandler {
   private final RecordingReader reader;
   private final ApiHosts hosts;
   private final TeamTrafficSettings settings;
   private final ExchangeLog log;
   private final TrafficClock clock;

   public ImportHarFileHandler(RecordingReader reader, ApiHosts hosts, TeamTrafficSettings settings, ExchangeLog log,
         TrafficClock clock) {
      this.reader = reader;
      this.hosts = hosts;
      this.settings = settings;
      this.log = log;
      this.clock = clock;
   }

   public HarImportReport handle(ImportHarFile command) {
      Recording recording = reader.recording(command.file());
      ServedHosts served = hosts.servedTo(command.teamSpaceId());
      ExposedCredentials exposed = recording.exposedCredentials(served.credentials());
      if (exposed.any()) {
         throw new HarCarriesCredentials(exposed.headers(), exposed.queryParameters());
      }
      RecordingImport imported = recording.within(served);
      if (imported.any()) {
         keep(command.teamSpaceId(), imported);
      }
      return new HarImportReport(imported.exchanges().count(), imported.ignored().count(),
            imported.exchanges().incompleteCount());
   }

   private void keep(TeamSpaceId teamSpace, RecordingImport imported) {
      Instant now = clock.now();
      log.append(teamSpace, new ReceivedTraffic(now, imported.reception()));
      log.forgetBefore(teamSpace, settings.settingsOf(teamSpace).retention().oldestKept(now));
   }
}
