package io.github.qa.foundry.infrastructure.persistence.traffic;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.traffic.port.QueuedTraces;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.QueueCapacity;
import io.github.qa.foundry.domain.traffic.Span;
import io.github.qa.foundry.domain.traffic.SpanAttributes;
import io.github.qa.foundry.domain.traffic.SpanCount;
import io.github.qa.foundry.domain.traffic.SpanKind;
import io.github.qa.foundry.domain.traffic.Spans;
import java.util.Collections;
import java.util.Map;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The replica's queue between reception and keeping (E2.1, §11 Scalabilité):
 * first in first out, admitted by its capacity, its spans counted back out.
 */
class InMemoryTrafficQueueTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");

   private final InMemoryTrafficQueue queue = new InMemoryTrafficQueue(new QueueCapacity(new SpanCount(10)));

   @Test
   void givesTheExportsBackInTheOrderTheyWereQueuedAndCountsTheirSpansOut() {
      QueuedTraces first = traces(PAYMENTS, 3);
      QueuedTraces second = traces(CLAIMS, 4);

      assertTrue(queue.offer(first));
      assertTrue(queue.offer(second));
      assertEquals(new SpanCount(7), queue.queued().all());

      assertEquals(Optional.of(first), queue.next());
      assertEquals(new SpanCount(4), queue.queued().all());
      assertEquals(Optional.of(second), queue.next());
      assertEquals(Optional.empty(), queue.next());
      assertTrue(queue.queued().all().isNone());
   }

   @Test
   void refusesAnExportItsCapacityDoesNotAdmitAndKeepsNothingOfIt() {
      assertTrue(queue.offer(traces(PAYMENTS, 5)));
      assertTrue(queue.offer(traces(CLAIMS, 5)));

      assertFalse(queue.offer(traces(CLAIMS, 1)));
      assertEquals(new SpanCount(10), queue.queued().all());
   }

   private static QueuedTraces traces(TeamSpaceId teamSpaceId, int spans) {
      return new QueuedTraces(teamSpaceId, new Spans(
            Collections.nCopies(spans, new Span(SpanKind.SERVER, new SpanAttributes(Map.of("url.path", "/"))))));
   }
}
