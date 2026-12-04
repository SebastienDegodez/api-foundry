package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.ProposalDescription;
import io.github.qa.foundry.domain.proposal.ProposalNote;
import io.github.qa.foundry.domain.proposal.Provenance;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.ScenarioProvenance;
import java.util.HashSet;
import java.util.List;
import java.util.Set;

/**
 * Listens to what a proposal tells and keeps the scenarios read, the references
 * of its scenario items and of its notes {@code UncoveredScenario}, and the
 * scenarios traced, those of an item that would leave: every item but a
 * rejected or a withdrawn one (E1.3, E1.13, E4.3).
 */
final class ScenarioTraces implements ProposalDescription {
   /** The note Test design submits for a scenario nothing links. */
   static final String UNCOVERED_SCENARIO = "UncoveredScenario";

   private final Set<String> scenarios = new HashSet<>();
   private final Set<String> traced = new HashSet<>();

   @Override
   public void item(ReviewItemKey key, Provenance provenance, Decision decision) {
      provenance.scenario().map(ScenarioProvenance::reference).ifPresent(scenarios::add);
      provenance.scenario().filter(scenario -> decision.leaves()).map(ScenarioProvenance::reference)
            .ifPresent(traced::add);
   }

   @Override
   public void notes(List<ProposalNote> notes) {
      notes.stream().filter(note -> UNCOVERED_SCENARIO.equals(note.reason()))
            .forEach(note -> scenarios.addAll(note.parameters()));
   }

   ScenarioTraceReport report() {
      return new ScenarioTraceReport(traced.size(), scenarios.size());
   }
}
