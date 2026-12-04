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
      assertEquals(Optional.empty(), TrafficValue.named("a", "   "));
      assertEquals(Optional.empty(), TrafficValue.named("a", "\uFEFFSHIPPED"));
      assertEquals(Optional.empty(), TrafficValue.named("a", "SHIP\u202EDEP"));
      assertEquals(Optional.empty(), TrafficValue.named("a", "SHIP\u200BPED"));
      assertThrows(IllegalArgumentException.class, () -> new TrafficValue("a b", "v"));
      assertThrows(IllegalArgumentException.class, () -> new TrafficValue("a", ""));
   }

   @Test
   void aPlainValueOfAPlainFieldIsProposable() {
      assertTrue(new TrafficValue("order.status", "SHIPPED").isProposable());
      assertTrue(new TrafficValue("order.total", "-12.5").isProposable());
      assertTrue(new TrafficValue("order.quantity", "+3").isProposable());
      assertTrue(new TrafficValue("order.reference", "C-1042").isProposable());
      assertTrue(new TrafficValue("order.number", "4970101234567891").isProposable());
      assertTrue(new TrafficValue("order.created", "20250101").isProposable());
      assertTrue(new TrafficValue("account.number", "5551234567").isProposable());
      assertTrue(new TrafficValue("account.iban", "FR7630006000011234567890188").isProposable());
   }

   @ParameterizedTest
   @ValueSource(strings = {"alice.martin@gmail.com", "claire.martin@payments.fr", "4970101234567893",
         "4970 1012 3456 7893", "4970-1012-3456-7893", "4111.1111.1111.1111", "4111/1111/1111/1111",
         "FR7630006000011234567890189", "FR76 3000 6000 0112 3456 7890 189", "+33 6 12 34 56 78", "+33612345678",
         "0033612345678", "06 12 34 56 78", "06.12.34.56.78", "0612345678", "(555) 123-4567", "555-123-4567",
         "555.123.4567", "555/123/4567", "030/1234567", "+49/30/1234567"})
   void aValueShapedAsPersonalDataIsNeverProposable(String value) {
      assertFalse(new TrafficValue("customer.contact", value).isProposable());
   }

   @ParameterizedTest
   @ValueSource(strings = {"=HYPERLINK(\"http://evil\")", "+cmd|' /C calc'!A0", "-2+3", "@SUM(A1:A2)", "=1"})
   void aValueReadAsASpreadsheetFormulaIsNeverProposable(String value) {
      assertFalse(new TrafficValue("order.note", value).isProposable());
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
