package io.github.qa.foundry.domain.contract;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Set;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.api.Test;

/**
 * The boundaries of the rules of {@code foundry v1} (E1.9) that the audit's
 * reference contract does not reach: what counts as a client error, an example,
 * a word of a name, a local reference; and how a report counts its findings.
 */
class AuditRulesTest {
   private static final Site POST_ORDERS = Site.operation(new OperationKey("POST /orders"));

   @ParameterizedTest
   @CsvSource({"4XX, true", "4xx, true", "400, true", "404, true", "499, true", "default, false", "500, false",
         "2XX, false", "4000, false", "40, false"})
   void aClientErrorIsA4xxStatus(String status, boolean clientError) {
      assertEquals(clientError, new DeclaredResponse(status, ResponseBody.NONE).clientError());
   }

   @ParameterizedTest
   @CsvSource({"WITHOUT_EXAMPLE, NONE, true", "NONE, NONE, false", "WITH_EXAMPLE, WITHOUT_EXAMPLE, false",
         "WITHOUT_EXAMPLE, WITHOUT_EXAMPLE, true"})
   void anOperationLacksExamplesWhenItsBodiesHaveNone(ResponseBody first, ResponseBody second, boolean lacking) {
      DeclaredResponses responses = new DeclaredResponses(
            List.of(new DeclaredResponse("200", first), new DeclaredResponse("404", second)));

      assertEquals(lacking, responses.lackExamples());
   }

   @ParameterizedTest
   @CsvSource({"orderId, order id", "order_id, order id", "_order_id, order id", "Order-Id, order id",
         "orderID, order id", "HTTPStatus, http status", "status, status"})
   void aNameReadsItsWordsWhateverItsCase(String spelling, String words) {
      assertEquals(words, new PropertyName(spelling, Location.of(POST_ORDERS, 1)).words());
   }

   @Test
   void onlyALocalReferenceIsJudged() {
      ContractReferences references = new ContractReferences(
            List.of(new Reference("common.yaml#/components/schemas/Money", Location.of(POST_ORDERS, 3)),
                  new Reference("#/components/schemas/Adress", Location.of(POST_ORDERS, 4))),
            Set.of("#/components/schemas/Address"));

      assertEquals(List.of("#/components/schemas/Adress"),
            references.unresolved().stream().map(Reference::target).toList());
   }

   @Test
   void aReportCountsItsErrorsAndWarningsAndCitesEachRuleOnce() {
      ContractOutline contract = new ContractOutline(null,
            new OutlineBody(
                  new OperationOutlines(
                        List.of(new OperationOutline(Location.of(POST_ORDERS, 2), new DeclaredResponses(List.of())))),
                  new ContractTerms(new ContractReferences(List.of(), Set.of()), new PropertyNames(List.of()))));
      AuditRule errorResponses = new ErrorResponsesRule();
      AuditRule twice = new AuditRule() {
         @Override
         public RuleDescriptor descriptor() {
            return errorResponses.descriptor();
         }

         @Override
         public RuleLevel level() {
            return errorResponses.level();
         }

         @Override
         public List<Observation> observe(ContractOutline outline) {
            return List.of(errorResponses.observe(outline).getFirst(), errorResponses.observe(outline).getFirst());
         }
      };

      Findings findings = new Ruleset(new RuleIdentity("twice", 1), List.of(twice, new NamingRule())).audit(contract)
            .findings();

      assertEquals(List.of(2L, 0L), List.of(findings.errors(), findings.warnings()));
      assertEquals(List.of("audit.error-responses v1 error"), findings.citations().stream()
            .map(citation -> citation.rule().identity().text() + " " + citation.level().identifier()).toList());
   }

   @Test
   void familiesLevelsAndSitesAreWrittenAsReportsWriteThem() {
      assertEquals(List.of("error-responses", "warning", "component", "operation"),
            List.of(RuleFamily.ERROR_RESPONSES.identifier(), RuleLevel.WARNING.identifier(),
                  Site.component("#/components/schemas/Payment").kind().identifier(), POST_ORDERS.kind().identifier()));
   }
}
