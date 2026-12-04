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
 * The value a correction teaches (E4.2): the text the person wrote, a JSON
 * string without its quotes, a scalar only, bounded, never masked nor shaped as
 * a secret (§11 Données); written into a memory file as YAML reads it back.
 */
class MemoryValueTest {
   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"\"SOLD_OUT\"|SOLD_OUT", "42|42", "-1.5|-1.5", "true|true",
         "CUS-20931|CUS-20931", "\"say \\\"hi\\\"\"|say \"hi\"", "\"a\\\\b\"|a\\b", "\"a\\/b\"|a/b",
         "\"a\\nb\"|\"a\\nb\"", "\"unclosed|\"unclosed"})
   void theValueIsTheTextWrittenAJsonStringWithoutItsQuotes(String written, String learned) {
      assertEquals(Optional.of(new MemoryValue(learned)), MemoryValue.corrected(written));
   }

   @ParameterizedTest
   @ValueSource(strings = {"{\"id\":1}", " [1, 2]", "null", "null ", "\"\"", "   ", "***", "xxxx", "XXXXXXXX",
         "REDACTED", "[masked]", "<hidden>", "••••", "####", "(removed)", "{filtered}",
         "ghp_aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "github_pat_aaaaaaaaaaaaaaaaaaaaaa", "AKIAABCDEFGHIJKLMNOP",
         "xoxb-1234567890-abc", "sk_live_aaaaaaaaaaaaaaaa", "AIzaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
         "eyJhbGciOiJI.eyJzdWIiOjEy.SflKxwRJSMeK", "-----BEGIN RSA PRIVATE KEY-----", "a\u0007b"})
   void anObjectAnArrayNullAMaskedOrSecretValueTeachesNothing(String written) {
      assertEquals(Optional.empty(), MemoryValue.corrected(written));
   }

   @Test
   void noValueTeachesNothing() {
      assertEquals(Optional.empty(), MemoryValue.corrected(null));
      assertEquals(Optional.empty(), MemoryValue.named(null));
   }

   @Test
   void aValueHoldsAtMost128CharactersAndNoControlOne() {
      String longest = "a".repeat(128);

      assertEquals(Optional.of(new MemoryValue(longest)), MemoryValue.named(longest));
      assertEquals(Optional.empty(), MemoryValue.named(longest + "a"));
      assertEquals(Optional.empty(), MemoryValue.named("a\tb"));
      assertEquals(Optional.empty(), MemoryValue.named("a\u0085b"));
      assertEquals(Optional.empty(), MemoryValue.named("a\u2028b"));
      assertEquals(Optional.empty(), MemoryValue.named("a\u2029b"));
      assertEquals(Optional.empty(), MemoryValue.named(" "));
      assertThrows(IllegalArgumentException.class, () -> new MemoryValue(longest + "a"));
      assertThrows(IllegalArgumentException.class, () -> new MemoryValue("a\nb"));
   }

   @Test
   void aNamedValueIsNotCheckedForSecretsButTellsWhetherItIsSafe() {
      assertFalse(new MemoryValue("***").isSafe());
      assertFalse(new MemoryValue("key ghp_aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa").isSafe());
      assertTrue(new MemoryValue("CUS-20931").isSafe());
      assertTrue(new MemoryValue("xxx").isSafe());
      assertTrue(new MemoryValue("Max").isSafe());
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"CUS-20931|CUS-20931", "42|42", "-1.5|-1.5", "0|0", "a.b@c+d/e|a.b@c+d/e",
         "yes|\"yes\"", "No|\"No\"", "true|\"true\"", "null|\"null\"", "off|\"off\"", "007|\"007\"", "1.|\"1.\"",
         "-x|\"-x\"", "SOLD OUT|\"SOLD OUT\"", "a: b|\"a: b\"", "say \"hi\"|\"say \\\"hi\\\"\"", "a\\b|\"a\\\\b\"",
         "_x|\"_x\""})
   void aValueIsWrittenPlainWhenYamlReadsItBackAsTheSameText(String text, String item) {
      assertEquals(item, new MemoryValue(text).yamlItem());
   }
}
