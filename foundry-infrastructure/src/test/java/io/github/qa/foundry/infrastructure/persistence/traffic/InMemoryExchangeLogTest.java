package io.github.qa.foundry.infrastructure.persistence.traffic;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.Exchange;
import io.github.qa.foundry.domain.traffic.Flow;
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
      InMemoryExchangeLog log = new InMemoryExchangeLog(2, 1_000, 10_000);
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
   void countsTheCharactersOfEachExchangeAndWhatHoldsIt() {
      // GET + /pastry/Baba + size=S + accept application/json + {} → 3 + 12 + 6 + 22
      // + 2, plus 512 for the objects holding the exchange
      assertEquals(557, InMemoryExchangeLog.characters(received(NOW, 0, List.of(exchange("{}")))));
      assertEquals(1114, InMemoryExchangeLog.characters(received(NOW, 0, List.of(exchange("{}"), exchange("{}")))));
      assertEquals(0, InMemoryExchangeLog.characters(received(NOW, 0, List.of())));
   }

   @Test
   void countsTheServiceAndTheHostOfItsFlow() {
      Exchange plain = exchange("{}");
      // + orders-svc + orders.local → 10 + 12
      Exchange named = new Exchange(Flow.observed(Optional.of("orders-svc"), Optional.of("orders.local")),
            plain.call());
      assertEquals(579, InMemoryExchangeLog.characters(received(NOW, 0, List.of(named))));
   }

   @Test
   void tinyExchangesCostWhatHoldsThemSoATeamSpaceCannotKeepCountlessOnes() {
      InMemoryExchangeLog log = new InMemoryExchangeLog(1_000, 5_000, 1_000_000);
      for (int second = 0; second < 20; second++) {
         log.append(PAYMENTS, received(NOW.plusSeconds(second), 1, List.of(exchange(""))));
      }
      assertEquals(9, log.history(PAYMENTS).ignoredCount());
   }

   @Test
   void forgetsTheOldestPastItsCharactersButKeepsTheLastReceptionAlone() {
      InMemoryExchangeLog log = new InMemoryExchangeLog(10, 1_200, 10_000);
      log.append(PAYMENTS, received(NOW.minusSeconds(30), 1, List.of(exchange("{}"))));
      log.append(PAYMENTS, received(NOW.minusSeconds(20), 2, List.of(exchange("{}"))));
      assertEquals(3, log.history(PAYMENTS).ignoredCount());

      log.append(PAYMENTS, received(NOW.minusSeconds(10), 4, List.of(exchange("{}"))));
      assertEquals(6, log.history(PAYMENTS).ignoredCount());

      log.append(PAYMENTS, received(NOW, 8, List.of(exchange("x".repeat(1_000)))));
      assertEquals(8, log.history(PAYMENTS).ignoredCount());
      log.forgetBefore(PAYMENTS, NOW.minusSeconds(1));
      log.append(PAYMENTS, received(NOW, 16, List.of(exchange("{}"))));
      assertEquals(16, log.history(PAYMENTS).ignoredCount());
   }

   @Test
   void forgetsTheOldestReceptionOfTheReplicaPastTheCharactersOfAllTeamSpaces() {
      InMemoryExchangeLog log = new InMemoryExchangeLog(10, 10_000, 1_700);
      log.append(PAYMENTS, received(NOW.minusSeconds(30), 1, List.of(exchange("{}"))));
      log.append(CLAIMS, received(NOW.minusSeconds(20), 2, List.of(exchange("{}"))));
      log.append(PAYMENTS, received(NOW.minusSeconds(10), 4, List.of(exchange("{}"))));
      assertEquals(5, log.history(PAYMENTS).ignoredCount());
      assertEquals(2, log.history(CLAIMS).ignoredCount());

      log.append(PAYMENTS, received(NOW, 8, List.of(exchange("{}"))));
      assertEquals(Set.of(PAYMENTS, CLAIMS), log.teamSpaces());
      assertEquals(12, log.history(PAYMENTS).ignoredCount());
      assertEquals(2, log.history(CLAIMS).ignoredCount());

      log.append(CLAIMS, received(NOW.plusSeconds(10), 16, List.of(exchange("x".repeat(2_000)))));
      assertEquals(Set.of(CLAIMS), log.teamSpaces());
      assertEquals(16, log.history(CLAIMS).ignoredCount());

      log.forgetBefore(CLAIMS, NOW.plusSeconds(20));
      log.append(PAYMENTS, received(NOW.plusSeconds(20), 32, List.of(exchange("{}"))));
      log.append(CLAIMS, received(NOW.plusSeconds(30), 64, List.of(exchange("{}"))));
      log.append(PAYMENTS, received(NOW.plusSeconds(40), 128, List.of(exchange("{}"))));
      assertEquals(160, log.history(PAYMENTS).ignoredCount());
      assertEquals(64, log.history(CLAIMS).ignoredCount());
   }

   @Test
   void itsTrafficIsCompleteSinceTheFirstReceptionThoughARetentionForgetsIt() {
      InMemoryExchangeLog log = new InMemoryExchangeLog(10, 10_000, 100_000);
      assertEquals(Optional.empty(), log.completeSince(PAYMENTS));
      log.append(PAYMENTS, received(NOW.minusSeconds(30), 0, List.of()));
      log.append(PAYMENTS, received(NOW.minusSeconds(10), 0, List.of()));
      log.forgetBefore(PAYMENTS, NOW.minusSeconds(20));

      assertEquals(Optional.of(NOW.minusSeconds(30)), log.completeSince(PAYMENTS));
      assertEquals(Optional.empty(), log.completeSince(CLAIMS));
   }

   @Test
   void onceABoundMadeItForgetAReceptionItsTrafficIsCompleteOnlySinceTheOldestKept() {
      InMemoryExchangeLog log = new InMemoryExchangeLog(2, 10_000, 100_000);
      log.append(PAYMENTS, received(NOW.minusSeconds(30), 0, List.of()));
      log.append(PAYMENTS, received(NOW.minusSeconds(20), 0, List.of()));
      assertEquals(Optional.of(NOW.minusSeconds(30)), log.completeSince(PAYMENTS));
      log.append(PAYMENTS, received(NOW.minusSeconds(10), 0, List.of()));

      assertEquals(Optional.of(NOW.minusSeconds(20)), log.completeSince(PAYMENTS));
   }

   @Test
   void whenAnotherTeamSpaceMakesTheReplicaForgetAReceptionItsTrafficIsCompleteOnlySinceTheOldestKept() {
      InMemoryExchangeLog log = new InMemoryExchangeLog(10, 10_000, 1_700);
      log.append(PAYMENTS, received(NOW.minusSeconds(30), 0, List.of(exchange("{}"))));
      log.append(PAYMENTS, received(NOW.minusSeconds(20), 0, List.of(exchange("{}"))));
      log.append(CLAIMS, received(NOW.minusSeconds(10), 0, List.of(exchange("{}"))));
      assertEquals(Optional.of(NOW.minusSeconds(30)), log.completeSince(PAYMENTS));

      log.append(CLAIMS, received(NOW, 0, List.of(exchange("{}"))));

      assertEquals(Optional.of(NOW.minusSeconds(20)), log.completeSince(PAYMENTS));
      assertEquals(Optional.of(NOW.minusSeconds(10)), log.completeSince(CLAIMS));
      log.append(CLAIMS, received(NOW.plusSeconds(10), 0, List.of(exchange("{}"))));
      assertEquals(Set.of(CLAIMS), log.teamSpaces());
      assertEquals(Optional.empty(), log.completeSince(PAYMENTS));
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
