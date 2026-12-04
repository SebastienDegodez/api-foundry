package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * A value observed in traffic is bounded and never a secret, a masked or a
 * synthetic value (E4.7, §11 Données).
 */
class TrafficValueTest {

   @Test
   void namesAValueOfADottedFieldWithinBounds() {
      assertEquals(Optional.of(new TrafficValue("order.status", "SHIPPED")),
            TrafficValue.named("order.status", "SHIPPED"));
      assertEquals("status", new TrafficValue("order.status", "SHIPPED").name());
      assertEquals("status", new TrafficValue("status", "SHIPPED").name());
      assertTrue(TrafficValue.named("a".repeat(128), "v".repeat(128)).isPresent());
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"a.b;c|v", "a..b|v", ".a|v", "order.status|''"})
   void namesNothingOutOfShape(String field, String value) {
      assertEquals(Optional.empty(), TrafficValue.named(field, value));
   }

   @Test
   void namesNothingOutOfBoundsOrNull() {
      assertEquals(Optional.empty(), TrafficValue.named("a".repeat(129), "v"));
      assertEquals(Optional.empty(), TrafficValue.named("a", "v".repeat(129)));
      assertEquals(Optional.empty(), TrafficValue.named(null, "v"));
      assertEquals(Optional.empty(), TrafficValue.named("a", null));
      assertEquals(Optional.empty(), TrafficValue.named("a", "line\nbreak"));
      assertEquals(Optional.empty(), TrafficValue.named("a", "para\u2029graph"));
      assertThrows(IllegalArgumentException.class, () -> new TrafficValue("a b", "v"));
      assertThrows(IllegalArgumentException.class, () -> new TrafficValue("a", ""));
   }

   @Test
   void aPlainValueOfAPlainFieldIsProposable() {
      assertTrue(new TrafficValue("order.status", "SHIPPED").isProposable());
      assertTrue(new TrafficValue("customer.email", "claire.martin@payments.fr").isProposable());
   }

   @ParameterizedTest
   @ValueSource(strings = {"password", "user.password", "card.cvv", "accessToken", "client_secret", "userPwd"})
   void aCredentialFieldIsNeverProposable(String field) {
      assertFalse(new TrafficValue(field, "Sup3r-Secret").isProposable());
   }

   @ParameterizedTest
   @ValueSource(strings = {"***", "xxxx", "REDACTED", "[masked]", "ghp_abcdefghijklmnopqrstuvwxyz0123456789AB",
         "AKIAABCDEFGHIJKLMNOP", "lea.durand@example.com", "192.0.2.10", "https://example.com/orders/C-1042"})
   void aMaskedSecretOrSyntheticValueIsNeverProposable(String value) {
      assertFalse(new TrafficValue("order.code", value).isProposable());
   }
}
