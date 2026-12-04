package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * The values the generators of PRD §9 and the documentation ranges reserve for
 * examples are synthetic, never enriching a dictionary (E4.7).
 */
class SyntheticValuesTest {

   @ParameterizedTest
   @ValueSource(strings = {"lea.durand@example.com", "LEA@EXAMPLE.ORG", "a@shop.example.net", "a@b.example",
         "a@host.test", "a@x.invalid", "a@app.localhost", "https://example.com/orders/C-1042", "http://example.org",
         "https://user@api.example.com:8443/x?y#z", "ftp://files.test/a", "192.0.2.10", "198.51.100.7", "203.0.113.255",
         "http://192.0.2.10/orders", "a@192.0.2.1"})
   void holdsTheReservedValues(String value) {
      assertTrue(SyntheticValues.holds(value));
   }

   @ParameterizedTest
   @ValueSource(strings = {"claire.martin@payments.fr", "a@example.com.evil.fr", "a@myexample.com",
         "https://payments.fr/orders", "https://example.com.payments.fr/", "192.0.3.10", "10.0.0.1", "SHIPPED",
         "example.com", "a b@example.com", "https://example.company/x", "1192.0.2.10"})
   void doesNotHoldOtherValues(String value) {
      assertFalse(SyntheticValues.holds(value));
   }
}
