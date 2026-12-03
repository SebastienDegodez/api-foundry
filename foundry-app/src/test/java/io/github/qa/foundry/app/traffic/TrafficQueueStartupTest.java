package io.github.qa.foundry.app.traffic;

import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * Foundry does not start with a span queue that holds no span (E2.1, §11
 * Scalabilité): the composition root builds the queue when the receiver starts,
 * and its refusal names the setting an operator changes.
 */
class TrafficQueueStartupTest {
   @ParameterizedTest
   @ValueSource(ints = {0, -1})
   void aQueueOfNoSpanStopsTheStartNamingItsSetting(int spans) {
      IllegalArgumentException refusal = assertThrows(IllegalArgumentException.class,
            () -> new TrafficWiring().trafficQueue(spans));

      assertTrue(refusal.getMessage().contains("foundry.traffic.queue-spans"), refusal.getMessage());
   }
}
