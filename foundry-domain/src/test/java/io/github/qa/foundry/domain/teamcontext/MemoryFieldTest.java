package io.github.qa.foundry.domain.teamcontext;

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
 * The field a correction teaches (E4.2): the corrected path without its place
 * in the example nor its array indexes, bounded, never a credential (§11
 * Données).
 */
class MemoryFieldTest {
   @ParameterizedTest
   @CsvSource({"response.body[0].customer.id, customer.id", "request.body.customer.id, customer.id",
         "request.parameters.orderId, orderId", "request.body.items[12].sku, items.sku",
         "response.body.status, status"})
   void theFieldIsThePathWithoutItsPlaceNorItsIndexes(String path, String field) {
      assertEquals(Optional.of(new MemoryField(field)), MemoryField.learnedAt(path));
   }

   @ParameterizedTest
   @ValueSource(strings = {"request.body", "response.status", "request.headers.x-id", "request.body.a b",
         "request.body.a..b", "request.body.", "customer.id"})
   void aPathOutOfAPlaceOrOfAnotherShapeTeachesNothing(String path) {
      assertEquals(Optional.empty(), MemoryField.learnedAt(path));
   }

   @Test
   void noPathTeachesNothing() {
      assertEquals(Optional.empty(), MemoryField.learnedAt(null));
   }

   @Test
   void aFieldHoldsAtMost128Characters() {
      String longest = "a".repeat(64) + "." + "b".repeat(63);

      assertEquals(Optional.of(new MemoryField(longest)), MemoryField.named(longest));
      assertEquals(Optional.empty(), MemoryField.named(longest + "b"));
      assertEquals(Optional.empty(), MemoryField.named(null));
      assertEquals(Optional.empty(), MemoryField.named(""));
      assertThrows(IllegalArgumentException.class, () -> new MemoryField(longest + "b"));
      assertThrows(IllegalArgumentException.class, () -> new MemoryField("customer id"));
   }

   @ParameterizedTest
   @ValueSource(strings = {"user.password", "passwd", "account.passphrase", "client_secret", "accessToken", "x.apiKey",
         "api-key", "authorization", "credentials", "card.pin", "cvv", "card.CVC", "headers.Authorization"})
   void aFieldNamingACredentialIsKnown(String name) {
      assertTrue(new MemoryField(name).namesCredential(), name);
   }

   @ParameterizedTest
   @ValueSource(strings = {"customer.id", "pinned", "spinner", "shipping", "options", "status", "cvvx"})
   void aFieldNamingNoCredentialIsNot(String name) {
      assertFalse(new MemoryField(name).namesCredential(), name);
   }

   @Test
   void aFieldIsNamedByItsKeyIgnoringCaseAndSurroundingSpaces() {
      MemoryField field = new MemoryField("customer.id");

      assertTrue(field.isNamed(" Customer.ID "));
      assertFalse(field.isNamed("customer"));
      assertFalse(field.isNamed(null));
   }

   @Test
   void itsFileIsNamedAfterIt() {
      assertEquals(new DictionaryName("order.status.yaml"), new MemoryField("order.status").fileName(1));
      assertEquals(new DictionaryName("order.status-2.yaml"), new MemoryField("order.status").fileName(2));
   }
}
