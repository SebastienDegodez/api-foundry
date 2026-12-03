package io.github.qa.foundry.application.traffic.command;

import io.github.qa.foundry.application.traffic.port.ExchangeLog;
import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;
import io.github.qa.foundry.application.traffic.port.TraceReader;
import io.github.qa.foundry.application.traffic.port.TrafficClock;
import io.github.qa.foundry.application.traffic.port.TrafficTokens;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.Reception;
import io.github.qa.foundry.domain.traffic.ReceivedTraffic;
import io.github.qa.foundry.domain.traffic.Spans;
import io.github.qa.foundry.domain.traffic.TrafficSettings;
import io.github.qa.foundry.domain.traffic.TrafficToken;
import io.github.qa.foundry.domain.traffic.TrafficTokenInvalid;
import java.time.Instant;
import java.util.Optional;

/**
 * Handles {@link IngestTraces}: the token designates the team space, refused
 * with {@link TrafficTokenRefused} before the export is read (E2.7); each HTTP
 * server span becomes an exchange, its bodies read from the team's body
 * attributes as they are (E2.2), every other span is ignored and counted
 * (E2.7); the reception is appended to that team space's log alone (§11
 * Isolation), and what its retention no longer keeps is forgotten (§11
 * Données).
 */
public final class IngestTracesHandler {
   private final TrafficTokens tokens;
   private final TeamTrafficSettings settings;
   private final TraceReader reader;
   private final ExchangeLog log;
   private final TrafficClock clock;

   public IngestTracesHandler(TrafficTokens tokens, TeamTrafficSettings settings, TraceReader reader, ExchangeLog log,
         TrafficClock clock) {
      this.tokens = tokens;
      this.settings = settings;
      this.reader = reader;
      this.log = log;
      this.clock = clock;
   }

   public ReceptionReport handle(IngestTraces command) {
      TeamSpaceId teamSpace = teamSpaceOf(command.token());
      TrafficSettings teamSettings = settings.settingsOf(teamSpace);
      Reception reception = new Spans(reader.spans(command.payload())).receive(teamSettings.bodies());
      Instant now = clock.now();
      log.append(teamSpace, new ReceivedTraffic(now, reception));
      log.forgetBefore(teamSpace, teamSettings.retention().oldestKept(now));
      return new ReceptionReport(reception.exchanges().count(), reception.ignored().count(),
            reception.exchanges().incompleteCount());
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
