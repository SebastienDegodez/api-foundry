package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.math.BigDecimal;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * The confidence score of a review item (E4.3, E4.6, H2): the weight each
 * origin text gets, the mean weight of an item's values with two decimals, the
 * share of each origin and the comparison to a team threshold. The examples are
 * those of the story, contract 1.00 and contract, generators and AI 0.64.
 */
class ConfidenceScoreTest {

   @ParameterizedTest
   @CsvSource({"reviewer, reviewer, 1.00", "technique boundary.values v1, technique, 1.00",
         "arazzo $steps.create.outputs.orderId, arazzo, 1.00", "arazzo $response.body#/status == 'PAID', arazzo, 1.00",
         "arazzo ORD-7, arazzo, 1.00", "arazzo $request.path.orderId, arazzo, 1.00", "arazzo, unknown, 0.00",
         "microcks expression, expression, 1.00", "contract, contract, 1.00",
         "gherkin features/pastry.feature#order, gherkin, 0.90", "dictionary pastry-names.csv, dictionary, 0.80",
         "memory customers.yaml, memory, 0.70", "traffic, traffic, 0.70", "dispatch key, dispatch, 0.60",
         "generators.format v1, generator, 0.60",
         "ai copilot-cli gpt-4.1 skill payments-iban-rules@a41f9c2, ai-skill, 0.50", "ai copilot-cli gpt-4.1, ai, 0.40",
         "ai copilot-cli gpt-4.1 skill payments-iban-rules, ai, 0.40", "traffic masked, masked, 0.00",
         "an origin no kind writes, unknown, 0.00", "contracts, unknown, 0.00", "reviewers, unknown, 0.00",
         "ai copilot-cli gpt-4.1 skill, unknown, 0.00", "generators.format v0, unknown, 0.00",
         "traffic observed, unknown, 0.00", "'', unknown, 0.00"})
   void eachOriginTextWeighsAsItsKind(String origin, String kind, String weight) {
      OriginKind read = OriginKind.of(origin);

      assertEquals(kind, read.text());
      assertEquals(new BigDecimal(weight), read.weight());
   }

   @ParameterizedTest
   @CsvSource({"'contract,contract,contract', 1.00",
         "'contract,generators.format v1,generators.format v1," + "generators.format v1,ai copilot-cli gpt-4.1', 0.64",
         "'dictionary a.csv', 0.80", "'contract,ai copilot-cli gpt-4.1,ai copilot-cli gpt-4.1', 0.60",
         "'gherkin s,memory m.yaml,dispatch key', 0.73"})
   void theScoreIsTheMeanWeightOfTheValuesWithTwoDecimalsRoundedHalfUp(String origins, String score) {
      assertEquals(Optional.of(new BigDecimal(score)), scoreOf(origins).score());
   }

   @ParameterizedTest
   @CsvSource({"0.63, false", "0.64, false", "0.65, true"})
   void anItemIsBelowAThresholdOnlyWhenItsScoreIsStrictlyLower(String threshold, boolean below) {
      ConfidenceScore mixed = scoreOf(
            "contract,generators.format v1,generators.format v1,generators.format v1,ai copilot-cli gpt-4.1");

      assertEquals(below, mixed.isBelow(new BigDecimal(threshold)));
   }

   @Test
   void theSharesFollowTheOrderOfTheKindsAndAddUpToTheScore() {
      ConfidenceScore mixed = scoreOf(
            "ai copilot-cli gpt-4.1,generators.format v1,contract,generators.format v1,generators.format v1");

      assertEquals(List.of(new OriginShare(OriginKind.CONTRACT, 1), new OriginShare(OriginKind.GENERATOR, 3),
            new OriginShare(OriginKind.AI, 1)), mixed.shares());
      assertEquals(List.of(new BigDecimal("0.20"), new BigDecimal("0.36"), new BigDecimal("0.08")),
            mixed.shares().stream().map(mixed::contribution).toList());
   }

   @Test
   void theContributionsAreRoundedByLargestRemainderSoTheyAlwaysAddUpToTheScore() {
      ConfidenceScore four = scoreOf("contract,gherkin s,dictionary a.csv,memory m.yaml");

      assertEquals(Optional.of(new BigDecimal("0.85")), four.score());
      assertEquals(
            List.of(new BigDecimal("0.25"), new BigDecimal("0.23"), new BigDecimal("0.20"), new BigDecimal("0.17")),
            four.contributions());
   }

   @Test
   void theLargestRemainderGoesFirstToTheShareThatLostTheMost() {
      ConfidenceScore three = scoreOf("contract,contract,ai copilot-cli gpt-4.1");

      assertEquals(Optional.of(new BigDecimal("0.80")), three.score());
      assertEquals(List.of(new BigDecimal("0.67"), new BigDecimal("0.13")), three.contributions());
   }

   @Test
   void theThresholdIsComparedToTheExactMeanNotToTheRoundedScore() {
      ConfidenceScore almost = scoreOf("dictionary a.csv,".repeat(19) + "memory m.yaml");

      assertEquals(Optional.of(new BigDecimal("0.79")), almost.score());
      assertTrue(almost.isBelow(new BigDecimal("0.80")));
      assertFalse(almost.isBelow(new BigDecimal("0.79")));
   }

   @Test
   void aValueOfUnknownOriginAndAMaskedValueWeighNothing() {
      ConfidenceScore traffic = scoreOf("microcks expression,traffic,traffic masked,an origin no kind writes");

      assertEquals(Optional.of(new BigDecimal("0.42")), traffic.score());
      assertEquals(List.of(new OriginShare(OriginKind.EXPRESSION, 1), new OriginShare(OriginKind.TRAFFIC, 1),
            new OriginShare(OriginKind.MASKED, 1), new OriginShare(OriginKind.UNKNOWN, 1)), traffic.shares());
      assertEquals(
            List.of(new BigDecimal("0.25"), new BigDecimal("0.17"), new BigDecimal("0.00"), new BigDecimal("0.00")),
            traffic.contributions());
   }

   @Test
   void anItemThatTracesNoValueHasNoScoreAndIsNeverBelow() {
      ConfidenceScore none = ConfidenceScore.of(ItemValues.none());

      assertEquals(Optional.empty(), none.score());
      assertTrue(none.shares().isEmpty());
      assertFalse(none.isBelow(BigDecimal.ONE));
   }

   @Test
   void aCorrectedValueIsScoredAsWrittenByAPerson() {
      Provenance provenance = new Provenance("boundary-values", Optional.empty(), new ItemValues(
            List.of(new ValueProvenance("request.body.price", "999.99", "ai copilot-cli gpt-4.1")), List.of()));

      Provenance corrected = provenance.corrected(new Correction("request.body.price", "999.98"));

      assertEquals(Optional.of(new BigDecimal("0.40")), provenance.confidence().score());
      assertEquals(Optional.of(new BigDecimal("1.00")), corrected.confidence().score());
      assertEquals("confidence.origins v1", ConfidenceScore.WEIGHTS.text());
   }

   private static ConfidenceScore scoreOf(String origins) {
      return ConfidenceScore.of(new ItemValues(Arrays.stream(origins.split(","))
            .map(origin -> new ValueProvenance("response.body.field", "\"value\"", origin)).toList(), List.of()));
   }
}
