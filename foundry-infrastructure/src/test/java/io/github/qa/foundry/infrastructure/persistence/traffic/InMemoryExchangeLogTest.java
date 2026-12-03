package io.github.qa.foundry.infrastructure.persistence.traffic;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.Exchange;
import io.github.qa.foundry.domain.traffic.ExchangeRequest;
import io.github.qa.foundry.domain.traffic.ExchangeResponse;
import io.github.qa.foundry.domain.traffic.Exchanges;
import io.github.qa.foundry.domain.traffic.Headers;
import io.github.qa.foundry.domain.traffic.HttpMessage;
import io.github.qa.foundry.domain.traffic.HttpMethod;
import io.github.qa.foundry.domain.traffic.IgnoredSpans;
import io.github.qa.foundry.domain.traffic.MessageBody;
import io.github.qa.foundry.domain.traffic.Reception;
import io.github.qa.foundry.domain.traffic.ReceivedTraffic;
import io.github.qa.foundry.domain.traffic.RequestLine;
import io.github.qa.foundry.domain.traffic.RequestTarget;
import io.github.qa.foundry.domain.traffic.StatusCode;
import java.time.Instant;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.TreeMap;
import org.junit.jupiter.api.Test;

/** The exchange log kept per team space in the replica's memory (§11). */
class InMemoryExchangeLogTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");
   private static final Instant NOW = Instant.parse("2026-12-03T14:02:00Z");

   @Test
   void keepsEachTeamSpaceApartForgetsTheOldestBeyondItsLimitAndBeforeARetention() {
      InMemoryExchangeLog log = new InMemoryExchangeLog(2, 1_000);
      log.append(PAYMENTS, received(NOW.minusSeconds(30), 1, List.of()));
      log.append(PAYMENTS, received(NOW.minusSeconds(20), 2, List.of()));
      log.append(PAYMENTS, received(NOW.minusSeconds(10), 3, List.of()));

      assertEquals(5, log.history(PAYMENTS).ignoredCount());
      log.forgetBefore(PAYMENTS, NOW.minusSeconds(15));
      assertEquals(3, log.history(PAYMENTS).ignoredCount());
      assertEquals(Optional.empty(), log.history(CLAIMS).lastReceivedAt());
      log.forgetBefore(CLAIMS, NOW);
      assertEquals(Set.of(PAYMENTS), log.teamSpaces());
      log.forgetBefore(PAYMENTS, NOW);
      assertEquals(Set.of(), log.teamSpaces());
   }

   @Test
   void countsTheCharactersOfEachExchange() {
      // GET + /pastry/Baba + size=S + accept application/json + {} → 3 + 12 + 6 + 22
      // + 2
      assertEquals(45, InMemoryExchangeLog.characters(received(NOW, 0, List.of(exchange("{}")))));
   }

   @Test
   void forgetsTheOldestPastItsCharactersButKeepsTheLastReceptionAlone() {
      InMemoryExchangeLog log = new InMemoryExchangeLog(10, 100);
      log.append(PAYMENTS, received(NOW.minusSeconds(30), 1, List.of(exchange("{}"))));
      log.append(PAYMENTS, received(NOW.minusSeconds(20), 2, List.of(exchange("{}"))));
      assertEquals(3, log.history(PAYMENTS).ignoredCount());

      log.append(PAYMENTS, received(NOW.minusSeconds(10), 4, List.of(exchange("{}"))));
      assertEquals(6, log.history(PAYMENTS).ignoredCount());

      log.append(PAYMENTS, received(NOW, 8, List.of(exchange("x".repeat(200)))));
      assertEquals(8, log.history(PAYMENTS).ignoredCount());
      log.forgetBefore(PAYMENTS, NOW.minusSeconds(1));
      log.append(PAYMENTS, received(NOW, 16, List.of(exchange("{}"))));
      assertEquals(16, log.history(PAYMENTS).ignoredCount());
   }

   private static Exchange exchange(String body) {
      return new Exchange(
            new ExchangeRequest(
                  new RequestLine(new HttpMethod("GET"), new RequestTarget("/pastry/Baba", Optional.of("size=S"))),
                  new HttpMessage(new Headers(new TreeMap<>(java.util.Map.of("accept", "application/json"))),
                        Optional.empty())),
            new ExchangeResponse(new StatusCode(200),
                  new HttpMessage(new Headers(new TreeMap<>()), Optional.of(new MessageBody(body)))));
   }

   private static ReceivedTraffic received(Instant at, int ignored, List<Exchange> exchanges) {
      return new ReceivedTraffic(at, new Reception(new Exchanges(exchanges), new IgnoredSpans(ignored)));
   }
}
