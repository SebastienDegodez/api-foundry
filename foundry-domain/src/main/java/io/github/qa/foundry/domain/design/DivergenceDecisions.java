package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * The decisions a team space took on its divergences, as its journal holds
 * them, the last one on each divergence standing (E2.10, E2.6): a later choice
 * on the same divergence replaces the former, and a rule is ignored for an API
 * while the last choice on one of its divergences is {@code rule-ignored}.
 */
public final class DivergenceDecisions {
   private final Map<DivergenceSubject, DivergenceDecided> latest;

   public DivergenceDecisions(List<DivergenceDecided> journaled) {
      Map<DivergenceSubject, DivergenceDecided> last = new LinkedHashMap<>();
      journaled.forEach(decided -> last.put(decided.verdict().subject(), decided));
      this.latest = Map.copyOf(last);
   }

   /** The decision standing on this divergence, none when nobody decided. */
   public Optional<DivergenceDecided> on(DivergenceSubject subject) {
      return Optional.ofNullable(latest.get(subject));
   }

   /** Whether this verdict is the choice already standing on its divergence. */
   public boolean repeats(DivergenceVerdict verdict) {
      return on(verdict.subject()).filter(decided -> decided.verdict().equals(verdict)).isPresent();
   }

   /** Whether a person ignored the rule of this divergence for its API. */
   public boolean ignoresRuleOf(DivergenceSubject subject) {
      return latest.values().stream().map(DivergenceDecided::verdict)
            .filter(verdict -> verdict.choice() == DivergenceChoice.RULE_IGNORED).map(DivergenceVerdict::subject)
            .anyMatch(ignored -> ignored.api().equals(subject.api()) && ignored.rule() == subject.rule());
   }

   /**
    * The follow-up of this divergence by the team's handling: ignored when its
    * rule is set so or ignored for its API, its rule's treatment otherwise, and
    * its API's mode.
    */
   public DivergenceFollowUp followUp(DivergenceSubject subject, DivergenceHandling handling) {
      RuleTreatment treatment = ignoresRuleOf(subject)
            ? RuleTreatment.IGNORE
            : handling.policy().treatments().of(subject.rule());
      return new DivergenceFollowUp(treatment, handling.modes().of(subject.api()));
   }
}
