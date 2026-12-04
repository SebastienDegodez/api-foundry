package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.time.Instant;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The follow-up of a divergence by the team's mode and rules and the decisions
 * of its journal (E2.6, E2.10, §14): alert, pull request, decision awaited, and
 * whether the traffic goes into the contract.
 */
class DivergenceFollowUpTest {
   private static final ApiIdentity ORDER_API = ApiIdentity.of("Order API", "1.3");
   private static final ApiIdentity CLAIMS_API = ApiIdentity.of("Claims API", "2.0");
   private static final Optional<DivergenceChoice> NOBODY = Optional.empty();

   @Test
   void theDefaultModeAlertsAndWaitsForAPersonToJudgeTheContractOutdated() {
      DivergenceFollowUp followUp = new DivergenceFollowUp(RuleTreatment.REQUIRE_DECISION,
            DivergenceMode.ALERT_PULL_REQUEST_ON_DEMAND);

      assertTrue(followUp.alerts());
      assertEquals(PullRequestTiming.ON_DEMAND, followUp.pullRequest());
      assertTrue(followUp.awaitsDecision(NOBODY));
      assertFalse(followUp.awaitsDecision(Optional.of(DivergenceChoice.IMPLEMENTATION_SUSPECT)));
      assertFalse(followUp.departs(NOBODY));
      assertTrue(followUp.departs(Optional.of(DivergenceChoice.CONTRACT_OUTDATED)));
      assertFalse(followUp.departs(Optional.of(DivergenceChoice.IMPLEMENTATION_SUSPECT)));
   }

   @Test
   void alertAndPrAndPrOnlyLetTheTrafficIntoTheContractWithoutAJudgement() {
      DivergenceFollowUp withAlert = new DivergenceFollowUp(RuleTreatment.SIGNAL,
            DivergenceMode.ALERT_AND_PULL_REQUEST);
      DivergenceFollowUp only = new DivergenceFollowUp(RuleTreatment.SIGNAL, DivergenceMode.PULL_REQUEST_ONLY);

      assertTrue(withAlert.alerts());
      assertEquals(PullRequestTiming.WITH_ALERT, withAlert.pullRequest());
      assertTrue(withAlert.departs(NOBODY));
      assertFalse(withAlert.awaitsDecision(NOBODY));
      assertFalse(only.alerts());
      assertEquals(PullRequestTiming.ONLY, only.pullRequest());
      assertTrue(only.departs(NOBODY));
      assertFalse(only.departs(Optional.of(DivergenceChoice.IMPLEMENTATION_SUSPECT)));
   }

   @Test
   void anIgnoredDivergenceRaisesNothing() {
      DivergenceFollowUp ignored = new DivergenceFollowUp(RuleTreatment.IGNORE, DivergenceMode.PULL_REQUEST_ONLY);

      assertFalse(ignored.alerts());
      assertEquals(PullRequestTiming.NONE, ignored.pullRequest());
      assertFalse(ignored.departs(NOBODY));
      assertFalse(ignored.departs(Optional.of(DivergenceChoice.CONTRACT_OUTDATED)));
      assertFalse(ignored.awaitsDecision(NOBODY));
      assertFalse(new DivergenceFollowUp(RuleTreatment.IGNORE, DivergenceMode.ALERT_AND_PULL_REQUEST).alerts());
   }

   @Test
   void theLastChoiceOnADivergenceStandsAndARuleIgnoredForAnApiIgnoresItsOtherDivergences() {
      DivergenceSubject status = subject(ORDER_API, "POST /orders", "201", DivergenceRule.VALUE_OUTSIDE_ENUM);
      DivergenceSubject other = subject(ORDER_API, "PUT /orders", "200", DivergenceRule.VALUE_OUTSIDE_ENUM);
      DivergenceSubject claims = subject(CLAIMS_API, "POST /orders", "201", DivergenceRule.VALUE_OUTSIDE_ENUM);
      DivergenceSubject email = subject(ORDER_API, "POST /orders", "request", DivergenceRule.REQUIRED_FIELD_ABSENT);
      DivergenceDecisions ignored = new DivergenceDecisions(List.of(decided(status, DivergenceChoice.CONTRACT_OUTDATED),
            decided(status, DivergenceChoice.RULE_IGNORED)));

      assertEquals(Optional.of(DivergenceChoice.RULE_IGNORED),
            ignored.on(status).map(decided -> decided.verdict().choice()));
      assertTrue(ignored.ignoresRuleOf(other));
      assertFalse(ignored.ignoresRuleOf(claims));
      assertFalse(ignored.ignoresRuleOf(email));
      assertTrue(ignored.repeats(new DivergenceVerdict(status, DivergenceChoice.RULE_IGNORED)));
      assertFalse(ignored.repeats(new DivergenceVerdict(status, DivergenceChoice.CONTRACT_OUTDATED)));
      assertFalse(ignored.repeats(new DivergenceVerdict(other, DivergenceChoice.RULE_IGNORED)));

      DivergenceDecisions decidedAgain = new DivergenceDecisions(List.of(decided(status, DivergenceChoice.RULE_IGNORED),
            decided(status, DivergenceChoice.CONTRACT_OUTDATED)));
      assertFalse(decidedAgain.ignoresRuleOf(other));
   }

   @Test
   void theFollowUpTakesTheTreatmentOfTheRuleAndTheModeOfTheApi() {
      DivergenceSubject status = subject(ORDER_API, "POST /orders", "201", DivergenceRule.VALUE_OUTSIDE_ENUM);
      DivergenceSubject header = subject(ORDER_API, "POST /orders", "201", DivergenceRule.HEADER_NOT_DECLARED);
      DivergenceHandling handling = new DivergenceHandling(
            new DivergenceModes(DivergenceMode.ALERT_PULL_REQUEST_ON_DEMAND,
                  Map.of(ORDER_API, DivergenceMode.PULL_REQUEST_ONLY)),
            new DivergencePolicy(new RuleTreatments(Map.of(DivergenceRule.HEADER_NOT_DECLARED, RuleTreatment.IGNORE)),
                  ContractUpdateMode.DOCUMENTED_ONLY));
      DivergenceDecisions none = new DivergenceDecisions(List.of());

      assertEquals(new DivergenceFollowUp(RuleTreatment.REQUIRE_DECISION, DivergenceMode.PULL_REQUEST_ONLY),
            none.followUp(status, handling));
      assertEquals(new DivergenceFollowUp(RuleTreatment.IGNORE, DivergenceMode.PULL_REQUEST_ONLY),
            none.followUp(header, handling));
      assertEquals(new DivergenceFollowUp(RuleTreatment.IGNORE, DivergenceMode.PULL_REQUEST_ONLY),
            new DivergenceDecisions(List.of(decided(status, DivergenceChoice.RULE_IGNORED))).followUp(status,
                  handling));
      assertEquals(RuleTreatment.SIGNAL, RuleTreatments.standard().of(DivergenceRule.STATUS_NOT_DECLARED));
   }

   private static DivergenceSubject subject(ApiIdentity api, String operation, String part, DivergenceRule rule) {
      return new DivergenceSubject(api, new DivergencePoint(new OperationKey(operation), new DivergenceKey(
            new DivergencePlace(part, new DivergenceField(DivergenceLocation.BODY, FieldPath.of("status"))), rule)));
   }

   // §14: the three modes as .foundry/config.yaml writes them, none for any other
   // text
   @Test
   void eachModeIsNamedAsTheTeamWritesIt() {
      assertEquals(List.of("alert-pr-on-demand", "alert-and-pr", "pr-only"),
            List.of(DivergenceMode.values()).stream().map(DivergenceMode::identifier).toList());
      assertEquals(Optional.of(DivergenceMode.PULL_REQUEST_ONLY), DivergenceMode.named("pr-only"));
      assertEquals(Optional.empty(), DivergenceMode.named("PR_ONLY"));
   }

   private static DivergenceDecided decided(DivergenceSubject subject, DivergenceChoice choice) {
      return new DivergenceDecided(new DivergenceVerdict(subject, choice),
            new DivergenceStamp(new Decider("ines"), Instant.parse("2026-12-04T10:00:00Z")));
   }
}
