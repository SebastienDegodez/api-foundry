package io.github.qa.foundry.application.traffic.command;

import io.github.qa.foundry.application.traffic.port.QueuedTraces;
import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;
import io.github.qa.foundry.application.traffic.port.TraceReader;
import io.github.qa.foundry.application.traffic.port.TrafficQueue;
import io.github.qa.foundry.application.traffic.port.TrafficTokens;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.Spans;
import io.github.qa.foundry.domain.traffic.TrafficToken;
import io.github.qa.foundry.domain.traffic.TrafficTokenInvalid;
import java.util.Optional;

/**
 * Handles {@link IngestTraces}: the token designates the team space, refused
 * with {@link TrafficTokenRefused} before the export is read (E2.7); a team
 * space that switched its reception off refuses it unparsed with
 * {@link TrafficReceptionSwitchedOff} (E2.5); the spans read in the export's
 * encoding (E2.1) enter the bounded queue between reception and keeping, or the
 * export is refused with {@link TrafficQueueFull} and nothing of it is kept
 * (§11 Scalabilité). Answers the export queued, which {@link KeepQueuedTraces}
 * keeps later.
 */
public final class IngestTracesHandler {
   private final TrafficTokens tokens;
   private final TeamTrafficSettings settings;
   private final TraceReader reader;
   private final TrafficQueue queue;

   public IngestTracesHandler(TrafficTokens tokens, TeamTrafficSettings settings, TraceReader reader,
         TrafficQueue queue) {
      this.tokens = tokens;
      this.settings = settings;
      this.reader = reader;
      this.queue = queue;
   }

   public QueuedTraces handle(IngestTraces command) {
      TeamSpaceId teamSpace = teamSpaceOf(command.token());
      if (!settings.receptionOf(teamSpace).receives()) {
         throw new TrafficReceptionSwitchedOff(teamSpace);
      }
      QueuedTraces traces = new QueuedTraces(teamSpace, new Spans(reader.spans(command.encoding(), command.payload())));
      if (!queue.offer(traces)) {
         throw new TrafficQueueFull();
      }
      return traces;
   }

   private TeamSpaceId teamSpaceOf(String token) {
      return issued(token).flatMap(tokens::teamSpaceOf).orElseThrow(TrafficTokenRefused::new);
   }

   private static Optional<TrafficToken> issued(String token) {
      try {
         return Optional.of(new TrafficToken(token));
      } catch (TrafficTokenInvalid notAToken) {
         return Optional.empty();
      }
   }
}
