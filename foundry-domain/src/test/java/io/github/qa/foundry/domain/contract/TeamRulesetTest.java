package io.github.qa.foundry.domain.contract;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * A team's ruleset (E1.18): the rules of {@code foundry}, the set
 * {@code security} when the team turns it on, each at the setting the team
 * gives it or at its own level; a disabled rule finds nothing and is counted; a
 * set, a rule or a setting Foundry does not know is refused, named.
 */
class TeamRulesetTest {
   private static final RuleIdentity PAYMENTS = new RuleIdentity("payments-team", 3);
   private static final Site GET_CLAIM = Site.operation(new OperationKey("GET /claims/{claimId}"));

   /** One unsecured operation without 4xx response nor example. */
   private static final ContractOutline CONTRACT = new ContractOutline(ApiIdentity.of("Claims API", "0.9"),
         new OutlineBody(
               new OperationOutlines(List.of(new OperationOutline(Location.of(GET_CLAIM, 8),
                     new OperationDeclaration(
                           new DeclaredResponses(List.of(new DeclaredResponse("200", ResponseBody.NONE))),
                           new OperationTraits(Set.of(OperationTrait.UNSECURED)))))),
               new ContractTerms(new ContractReferences(List.of(), Set.of()), new PropertyNames(List.of()))));

   @Test
   void withoutChoiceTheTeamRulesetIsFoundryAtDefaultLevels() {
      AuditReport report = Ruleset.of(PAYMENTS, RuleChoices.of(List.of(), Map.of())).audit(CONTRACT);

      assertEquals("payments-team v3", report.ruleset().text());
      assertEquals(0, report.ruleset().disabled().count());
      assertEquals(List.of("audit.error-responses v1 error"), citations(report),
            "no security rule without the set, though the operation is unsecured");
   }

   @Test
   void aRuleIsReportedAtTheLevelTheTeamSets() {
      AuditReport report = Ruleset.of(PAYMENTS, RuleChoices.of(List.of(), Map.of("audit.error-responses", "warning")))
            .audit(CONTRACT);

      assertEquals(List.of(1L, 0L), List.of(report.findings().warnings(), report.findings().errors()));
   }

   @Test
   void theSecuritySetAddsItsRulesAfterFoundrysAtTheirOwnLevels() {
      Ruleset ruleset = Ruleset.of(PAYMENTS,
            RuleChoices.of(List.of("security"), Map.of("security.rate-limits", "error")));

      assertEquals(14, ruleset.rules().values().size());
      assertEquals(List.of("audit.error-responses v1 error", "security.authentication v1 error"),
            citations(ruleset.audit(CONTRACT)));
      assertEquals(RuleSetting.ERROR, ruleset.rules().values().get(9).setting());
   }

   @Test
   void aDisabledRuleFindsNothingAndIsCounted() {
      AuditReport report = Ruleset
            .of(PAYMENTS,
                  RuleChoices.of(List.of("security"),
                        Map.of("audit.error-responses", "disabled", "security.authentication", "disabled")))
            .audit(CONTRACT);

      assertEquals(List.of(), citations(report));
      assertEquals(List.of("audit.error-responses v1", "security.authentication v1"),
            report.ruleset().disabled().values().stream().map(RuleIdentity::text).toList());
      assertEquals(2, report.ruleset().disabled().count());
   }

   @ParameterizedTest
   @CsvSource({"owasp, audit.naming, disabled, owasp", "security, audit.nameing, disabled, audit.nameing",
         "security, audit.naming, off, off", "'', security.authentication, error, security.authentication"})
   void anUnknownSetRuleOrSettingIsRefusedNamed(String set, String rule, String setting, String named) {
      AuditRulesInvalid refusal = assertThrows(AuditRulesInvalid.class,
            () -> RuleChoices.of(set.isEmpty() ? List.of() : List.of(set), Map.of(rule, setting)));

      assertEquals(named, refusal.entry());
   }

   @ParameterizedTest
   @CsvSource({"error, ERROR", "warning, WARNING", "disabled, DISABLED"})
   void aSettingIsWrittenInLowerCase(String text, RuleSetting setting) {
      assertEquals(Optional.of(setting), RuleSetting.named(text));
      assertEquals(text, setting.identifier());
   }

   @Test
   void onlyADisabledSettingHasNoLevel() {
      assertEquals(List.of(Optional.of(RuleLevel.ERROR), Optional.of(RuleLevel.WARNING), Optional.empty()),
            List.of(RuleSetting.ERROR.level(), RuleSetting.WARNING.level(), RuleSetting.DISABLED.level()));
      assertEquals(Optional.empty(), RuleSetting.named("ERROR"));
      assertEquals(Optional.of(RuleGroup.SECURITY), RuleGroup.named("security"));
      assertEquals(Optional.empty(), RuleGroup.named("SECURITY"));
   }

   @Test
   void foundryV1DisablesNothing() {
      assertEquals(List.of("foundry v1", "0"), List.of(Ruleset.foundry().audit(CONTRACT).ruleset().text(),
            String.valueOf(Ruleset.foundry().audit(CONTRACT).ruleset().disabled().count())));
   }

   private static List<String> citations(AuditReport report) {
      return report.findings().citations().stream()
            .map(citation -> citation.rule().identity().text() + " " + citation.level().identifier()).toList();
   }
}
