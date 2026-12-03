package io.github.qa.foundry.application.traffic.command;

import io.github.qa.foundry.application.traffic.port.ExchangeLog;
import io.github.qa.foundry.application.traffic.port.QueuedTraces;
import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;
import io.github.qa.foundry.application.traffic.port.TrafficClock;
import io.github.qa.foundry.application.traffic.port.TrafficQueue;
import io.github.qa.foundry.domain.traffic.ReceivedTraffic;
import io.github.qa.foundry.domain.traffic.Reception;
import io.github.qa.foundry.domain.traffic.TrafficSettings;
import java.time.Instant;
import java.util.Optional;

/**
 * Handles {@link KeepQueuedTraces}: the oldest export of the queue is kept for
 * its team space (§11 Scalabilité); each HTTP server span becomes an exchange,
 * its bodies read from the team's body attributes as they are (E2.2), every
 * other span is ignored and counted (E2.7); the reception is appended to that
 * team space's log alone (§11 Isolation), and what its retention no longer
 * keeps is forgotten (§11 Données). None when the queue is empty.
 */
public final class KeepQueuedTracesHandler {
   private final TrafficQueue queue;
   private final TeamTrafficSettings settings;
   private final ExchangeLog log;
   private final TrafficClock clock;

   public KeepQueuedTracesHandler(TrafficQueue queue, TeamTrafficSettings settings, ExchangeLog log,
         TrafficClock clock) {
      this.queue = queue;
      this.settings = settings;
      this.log = log;
      this.clock = clock;
   }

   public Optional<KeptTraces> handle(KeepQueuedTraces command) {
      return queue.next().map(this::keep);
   }

   private KeptTraces keep(QueuedTraces traces) {
      TrafficSettings teamSettings = settings.settingsOf(traces.teamSpaceId());
      Reception reception = traces.spans().receive(teamSettings.bodies());
      Instant now = clock.now();
      log.append(traces.teamSpaceId(), new ReceivedTraffic(now, reception));
      log.forgetBefore(traces.teamSpaceId(), teamSettings.retention().oldestKept(now));
      return new KeptTraces(traces, new ReceptionReport(reception.exchanges().count(), reception.ignored().count(),
            reception.exchanges().incompleteCount()));
   }
}
