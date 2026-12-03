package io.github.qa.foundry.application.traffic.command;

import io.github.qa.foundry.application.traffic.port.ApiHosts;
import io.github.qa.foundry.application.traffic.port.ExchangeLog;
import io.github.qa.foundry.application.traffic.port.RecordingReader;
import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;
import io.github.qa.foundry.application.traffic.port.TrafficClock;

/**
 * Handles {@link ImportHarFile} (E2.17).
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
      throw new UnsupportedOperationException("HAR import is not delivered yet");
   }
}
