package io.github.qa.foundry.app.traffic;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import org.junit.jupiter.api.Test;

/**
 * The connections of the OTLP receiver, in all and per remote address (E2.1,
 * §11 Innocuité).
 */
class ConnectionCountTest {
   private static final String COLLECTOR = "10.0.0.7";
   private static final String OTHER = "2001:db8::1";

   @Test
   void oneAddressHoldsAtMostItsShareAndTheOthersStillGetIn() {
      ConnectionCount count = new ConnectionCount(4, 2);
      assertTrue(count.admitted(COLLECTOR));
      assertTrue(count.admitted(COLLECTOR));
      assertFalse(count.admitted(COLLECTOR));
      assertEquals(2, count.openFrom(COLLECTOR));

      assertTrue(count.admitted(OTHER));
      assertEquals(3, count.open());
      count.released(COLLECTOR);
      assertTrue(count.admitted(COLLECTOR));
      assertEquals(2, count.openFrom(COLLECTOR));
   }

   @Test
   void noAddressGetsInPastTheConnectionsOfAll() {
      ConnectionCount count = new ConnectionCount(3, 2);
      assertTrue(count.admitted(COLLECTOR));
      assertTrue(count.admitted(COLLECTOR));
      assertTrue(count.admitted(OTHER));
      assertFalse(count.admitted("10.0.0.8"));
      assertEquals(0, count.openFrom("10.0.0.8"));
      assertEquals(3, count.open());

      count.released(OTHER);
      count.released(COLLECTOR);
      assertEquals(1, count.open());
      assertEquals(0, count.openFrom(OTHER));
      assertTrue(count.admitted("10.0.0.8"));
   }
}
