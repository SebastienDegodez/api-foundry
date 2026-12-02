package io.github.qa.foundry.domain.shared;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNotEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTimeoutPreemptively;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.time.Duration;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.NullAndEmptySource;
import org.junit.jupiter.params.provider.ValueSource;

class ContractFilePatternTest {
   private static final ContractFilePattern OPENAPI = new ContractFilePattern("**/openapi.{yaml,json}");

   @ParameterizedTest
   @ValueSource(strings = {"openapi.yaml", "orders/openapi.yaml", "apis/refunds/openapi.json"})
   void aLeadingDoubleStarMatchesTheRootFolderAndEverySubFolder(String path) {
      assertTrue(OPENAPI.matches(path));
   }

   @ParameterizedTest
   @ValueSource(strings = {"README.md", "refunds/openapi-notes.md", "openapi.yml"})
   void otherFilesAreNotContracts(String path) {
      assertFalse(OPENAPI.matches(path));
   }

   @ParameterizedTest
   @CsvSource({"openapi.yaml, openapi.yaml, true", "openapi.yaml, orders/openapi.yaml, false",
         "specs/*.yaml, specs/order.yaml, true"})
   void aPatternWithoutDoubleStarMatchesItsOwnFolder(String pattern, String path, boolean matches) {
      assertEquals(matches, new ContractFilePattern(pattern).matches(path));
   }

   @ParameterizedTest
   @NullAndEmptySource
   @ValueSource(strings = {"  ", "**/openapi.{yaml,json"})
   void aBlankPatternOrOneThatIsNotAGlobIsRefused(String pattern) {
      ContractFilePatternInvalid refusal = assertThrows(ContractFilePatternInvalid.class,
            () -> new ContractFilePattern(pattern));
      assertEquals(String.valueOf(pattern), refusal.text());
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"specs/[a-c]*.yaml | specs/billing.yaml | true",
         "specs/[a-c]*.yaml | specs/order.yaml | false", "specs/[!a-c]*.yaml | specs/order.yaml | true",
         "specs/?.yaml | specs/a.yaml | true", "specs/?.yaml | specs/ab.yaml | false",
         "specs/\\*.yaml | specs/*.yaml | true", "specs/\\*.yaml | specs/a.yaml | false",
         "*/openapi.yaml | a/b/openapi.yaml | false", "**/openapi.yaml | a/b/openapi.yaml | true",
         "{orders,refunds}/*.{yaml,json} | refunds/openapi.json | true",
         "{orders,refunds}/*.{yaml,json} | claims/openapi.json | false", "openapi.{yaml,} | openapi. | true",
         "specs/[a-c].yaml | specs/a.yaml | true", "specs/[a-c].yaml | specs/c.yaml | true",
         "specs/[a-c].yaml | specs/-.yaml | false", "specs/[b-c].yaml | specs/a.yaml | false",
         "specs/[a-b].yaml | specs/c.yaml | false", "specs/[ab].yaml | specs/b.yaml | true",
         "specs/[a-].yaml | specs/-.yaml | true", "specs/order* | specs/order-api | true",
         "specs/a*b | specs/ac | false", "{a,b,c,d}/{e,f,g,h}.yaml | d/h.yaml | true"})
   void wildcardsClassesEscapesAndGroupsMatchAsAGlob(String pattern, String path, boolean matches) {
      assertEquals(matches, new ContractFilePattern(pattern).matches(path));
   }

   @ParameterizedTest
   @ValueSource(strings = {"specs/[a-c.yaml", "specs/[].yaml", "specs/[z-a].yaml", "specs/\\", "{a,{b,c}}/x.yaml",
         "{{a,b}}/x.yaml", "{a,b,c,d,e}/{a,b,c,d}.yaml"})
   void aClassOrGroupLeftOpenOrStandingForTooManyGlobsIsRefused(String pattern) {
      assertEquals(pattern,
            assertThrows(ContractFilePatternInvalid.class, () -> new ContractFilePattern(pattern)).text());
   }

   @Test
   void aPatternLongerThanItsBoundIsRefused() {
      String longest = "a".repeat(ContractFilePattern.MAXIMUM_LENGTH - "/*.yaml".length()) + "/*.yaml";
      assertTrue(new ContractFilePattern(longest).matches(longest.replace("*", "x")));
      assertThrows(ContractFilePatternInvalid.class, () -> new ContractFilePattern("b" + longest));
   }

   @Test
   void aPatternWithMoreWildcardsThanItsBoundIsRefused() {
      String most = "*".repeat(ContractFilePattern.MAXIMUM_WILDCARDS);
      assertTrue(new ContractFilePattern(most).matches("anything/at/all"));
      assertThrows(ContractFilePatternInvalid.class, () -> new ContractFilePattern(most + "?"));
   }

   @Test
   void aPatternBuiltToBacktrackStillMatchesALongPathAtOnce() {
      ContractFilePattern pattern = new ContractFilePattern("**a**a**a**b");
      String path = "a".repeat(4096);
      assertTimeoutPreemptively(Duration.ofSeconds(2), () -> assertFalse(pattern.matches(path)));
   }

   @Test
   void aPathLongerThanItsBoundIsNeverAContract() {
      ContractFilePattern every = new ContractFilePattern("**");
      String longest = "a/".repeat(ContractFilePattern.MAXIMUM_PATH_LENGTH / 2 - 1) + "bc";
      assertEquals(ContractFilePattern.MAXIMUM_PATH_LENGTH, longest.length());
      assertTrue(every.matches(longest));
      assertFalse(every.matches(longest + "c"));
   }

   @Test
   void twoPatternsWrittenAlikeAreEqual() {
      assertEquals(OPENAPI, new ContractFilePattern("**/openapi.{yaml,json}"));
      assertEquals(OPENAPI.hashCode(), new ContractFilePattern("**/openapi.{yaml,json}").hashCode());
      assertEquals("**/openapi.{yaml,json}", OPENAPI.toString());
      assertFalse(OPENAPI.equals(new ContractFilePattern("**/openapi.yaml")));
      assertNotEquals(OPENAPI.hashCode(), new ContractFilePattern("**/openapi.yaml").hashCode());
   }
}
