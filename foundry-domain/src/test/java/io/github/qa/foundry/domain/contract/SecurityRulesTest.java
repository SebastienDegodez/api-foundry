package io.github.qa.foundry.domain.contract;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Arrays;
import java.util.EnumSet;
import java.util.List;
import java.util.Set;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * The security rules inspired by the OWASP API Top 10 (E1.18, PRD « Sécurité de
 * l'audit »: the ten categories from the first version): each rule's category,
 * identifier and default level, and what each one finds in an outline, its
 * category first among the arguments.
 */
class SecurityRulesTest {
   private static final Site GET_CLAIM = Site.operation(new OperationKey("GET /claims/{claimId}"));
   private static final Site POST_CLAIMS = Site.operation(new OperationKey("POST /claims"));
   private static final Site SERVER = Site.component("#/servers/0");
   private static final Site CLAIM = Site.component("#/components/schemas/Claim");

   @Test
   void theSecuritySetCoversTheTenCategoriesInOrder() {
      assertEquals(IntStream.rangeClosed(1, 10).mapToObj(number -> "API" + number + ":2023").toList(),
            RuleGroup.SECURITY.rules().stream()
                  .map(rule -> rule.category().map(OwaspCategory::identifier).orElse("none")).toList());
      assertEquals(List.of("none"), RuleGroup.FOUNDRY.rules().stream()
            .map(rule -> rule.category().map(OwaspCategory::identifier).orElse("none")).distinct().toList());
   }

   @ParameterizedTest
   @CsvSource({"OBJECT_IDENTIFIERS, security.object-identifiers v1, warning",
         "AUTHENTICATION, security.authentication v1, error", "OPEN_SCHEMAS, security.open-schemas v1, warning",
         "UNBOUNDED_INPUTS, security.unbounded-inputs v1, warning",
         "FORBIDDEN_RESPONSES, security.forbidden-responses v1, warning",
         "RATE_LIMITS, security.rate-limits v1, warning", "URL_INPUTS, security.url-inputs v1, warning",
         "TRANSPORT, security.transport v1, error", "SERVER_INVENTORY, security.server-inventory v1, warning",
         "REMOTE_REFERENCES, security.remote-references v1, warning"})
   void eachRuleIsVersionedInTheSecurityFamilyAtItsDefaultLevel(SecurityRule rule, String identity, String level) {
      assertEquals(List.of(identity, "security", level), List.of(rule.descriptor().identity().text(),
            rule.descriptor().family().identifier(), rule.level().identifier()));
   }

   @Test
   void operationRulesFindTheOperationsTheirTraitsName() {
      ContractOutline contract = outline(
            List.of(operation(GET_CLAIM, 8, Set.of(OperationTrait.UNSECURED, OperationTrait.NUMERIC_IDENTIFIER), "200"),
                  operation(POST_CLAIMS, 20, Set.of(OperationTrait.CHANGES_STATE), "201", "4XX")),
            List.of(), List.of(), List.of());

      assertEquals(List.of("API1:2023 GET /claims/{claimId} 8"), found(SecurityRule.OBJECT_IDENTIFIERS, contract));
      assertEquals(List.of("API2:2023 GET /claims/{claimId} 8"), found(SecurityRule.AUTHENTICATION, contract));
      assertEquals(List.of(), found(SecurityRule.FORBIDDEN_RESPONSES, contract),
            "the unsecured one is the authentication rule's, the 4XX range answers 403");
      assertEquals(List.of(), found(SecurityRule.RATE_LIMITS, contract), "the 4XX range answers 429");
   }

   @Test
   void anOperationDeclaredPublicWithItsOwnEmptySecurityIsNotAnAuthenticationFinding() {
      ContractOutline contract = outline(
            List.of(operation(GET_CLAIM, 8, Set.of(OperationTrait.UNSECURED, OperationTrait.PUBLIC), "200")), List.of(),
            List.of(), List.of());

      assertEquals(List.of(), found(SecurityRule.AUTHENTICATION, contract));
      assertEquals(List.of(), found(SecurityRule.FORBIDDEN_RESPONSES, contract), "a public operation forbids nothing");
   }

   @Test
   void aSecuredOperationWithout403AndAStateChangeWithout429AreFound() {
      ContractOutline contract = outline(
            List.of(operation(GET_CLAIM, 8, Set.of(), "200", "404"),
                  operation(POST_CLAIMS, 20, Set.of(OperationTrait.CHANGES_STATE), "201", "403")),
            List.of(), List.of(), List.of());

      assertEquals(List.of("API5:2023 GET /claims/{claimId} 8"), found(SecurityRule.FORBIDDEN_RESPONSES, contract));
      assertEquals(List.of("API6:2023 POST /claims 20"), found(SecurityRule.RATE_LIMITS, contract));
      assertEquals(List.of(), found(SecurityRule.AUTHENTICATION, contract));
      assertEquals(List.of(), found(SecurityRule.OBJECT_IDENTIFIERS, contract));
   }

   @Test
   void markRulesFindTheirMarksTheUnboundedOnesAsOneFinding() {
      ContractOutline contract = outline(List.of(),
            List.of(mark(MarkKind.OPEN_SCHEMA, CLAIM, 40), mark(MarkKind.UNBOUNDED_SCHEMA, CLAIM, 42),
                  mark(MarkKind.UNBOUNDED_SCHEMA, POST_CLAIMS, 25), mark(MarkKind.PLAIN_HTTP_SERVER, SERVER, 5),
                  mark(MarkKind.UNDESCRIBED_SERVER, SERVER, 5)),
            List.of(), List.of());

      assertEquals(List.of("API3:2023 #/components/schemas/Claim 40"), found(SecurityRule.OPEN_SCHEMAS, contract));
      assertEquals(List.of("API4:2023 #/components/schemas/Claim 42, POST /claims 25"),
            found(SecurityRule.UNBOUNDED_INPUTS, contract));
      assertEquals(List.of("API8:2023 #/servers/0 5"), found(SecurityRule.TRANSPORT, contract));
      assertEquals(List.of("API9:2023 #/servers/0 5"), found(SecurityRule.SERVER_INVENTORY, contract));
   }

   @Test
   void aContractWithoutMarkGivesNoUnboundedFinding() {
      assertEquals(List.of(),
            found(SecurityRule.UNBOUNDED_INPUTS, outline(List.of(), List.of(), List.of(), List.of())));
   }

   @Test
   void urlNamesAndPlainHttpReferencesAreNamed() {
      ContractOutline contract = outline(List.of(),
            List.of(mark(MarkKind.INPUT_NAME, POST_CLAIMS, 22), mark(MarkKind.INPUT_NAME, POST_CLAIMS, 23),
                  mark(MarkKind.INPUT_NAME, CLAIM, 52), mark(MarkKind.INPUT_NAME, CLAIM, 51),
                  mark(MarkKind.INPUT_NAME, CLAIM, 53)),
            List.of(new Reference("HTTP://schemas.example.com/claim.yaml", Location.of(CLAIM, 44)),
                  new Reference("https://schemas.example.com/claim.yaml", Location.of(CLAIM, 45)),
                  new Reference("#/components/schemas/Claim", Location.of(POST_CLAIMS, 24))),
            List.of(name("callbackUrl", POST_CLAIMS, 22), name("redirect_uri", POST_CLAIMS, 23),
                  name("callbackUrl", CLAIM, 50), name("urlencoded", CLAIM, 51), name("webhook", CLAIM, 52),
                  name("claimId", CLAIM, 53), name("redirectUrl", CLAIM, 54)));

      assertEquals(
            List.of("API7:2023 callbackUrl POST /claims 22", "API7:2023 redirect_uri POST /claims 23",
                  "API7:2023 webhook #/components/schemas/Claim 52"),
            found(SecurityRule.URL_INPUTS, contract), "redirectUrl is not taken by a request");
      assertEquals(List.of("API10:2023 HTTP://schemas.example.com/claim.yaml #/components/schemas/Claim 44"),
            found(SecurityRule.REMOTE_REFERENCES, contract));
   }

   @ParameterizedTest
   @CsvSource({"403, 403, true", "4XX, 403, true", "4xx, 429, true", "404, 403, false", "5XX, 403, false",
         "default, 403, false"})
   void aResponseAnswersItsStatusOrItsRange(String status, String answered, boolean answers) {
      assertEquals(answers, new DeclaredResponse(status, ResponseBody.NONE).answers(answered));
   }

   @Test
   void everySecurityRuleIsHeldOnlyOnceTheSecuritySetIsOn() {
      RuleGroups foundry = new RuleGroups(EnumSet.of(RuleGroup.FOUNDRY));
      RuleGroups security = new RuleGroups(EnumSet.allOf(RuleGroup.class));

      assertEquals(List.of(false, true),
            List.of(foundry.hold("security.authentication"), security.hold("security.authentication")));
      assertEquals(EnumSet.allOf(SecurityRule.class).size(), Arrays.stream(SecurityRule.values())
            .filter(rule -> security.hold(rule.descriptor().identity().id())).count());
      assertEquals(true, foundry.hold("audit.naming"));
   }

   private static List<String> found(AuditRule rule, ContractOutline contract) {
      return rule.observe(contract).stream()
            .map(observation -> String.join(" ", observation.arguments().values()) + " "
                  + String.join(", ",
                        observation.locations().values().stream()
                              .map(location -> location.site().name() + " " + location.line().number()).toList()))
            .toList();
   }

   private static ContractOutline outline(List<OperationOutline> operations, List<ContractMark> marks,
         List<Reference> references, List<PropertyName> names) {
      return new ContractOutline(ApiIdentity.of("Claims API", "0.9"),
            new OutlineBody(new OperationOutlines(operations),
                  new OutlineFacts(
                        new ContractTerms(new ContractReferences(references, Set.of()), new PropertyNames(names)),
                        new ContractMarks(marks))));
   }

   private static OperationOutline operation(Site site, int line, Set<OperationTrait> traits, String... statuses) {
      return new OperationOutline(Location.of(site, line), new OperationDeclaration(
            new DeclaredResponses(
                  Arrays.stream(statuses).map(status -> new DeclaredResponse(status, ResponseBody.NONE)).toList()),
            new OperationTraits(traits)));
   }

   private static ContractMark mark(MarkKind kind, Site site, int line) {
      return new ContractMark(kind, Location.of(site, line));
   }

   private static PropertyName name(String spelling, Site site, int line) {
      return new PropertyName(spelling, Location.of(site, line));
   }
}
