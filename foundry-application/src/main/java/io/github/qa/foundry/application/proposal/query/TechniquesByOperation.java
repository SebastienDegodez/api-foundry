package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.ProposalDescription;
import io.github.qa.foundry.domain.proposal.Provenance;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.HashMap;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;

/**
 * Listens to the items a proposal tells about and keeps, per operation, the
 * techniques of those that would leave: every item but a rejected or a
 * withdrawn one (E1.13, E4.3).
 */
final class TechniquesByOperation implements ProposalDescription {
   private final Map<OperationKey, Set<TechniqueCode>> techniques = new HashMap<>();

   @Override
   public void item(ReviewItemKey key, Provenance provenance, Decision decision) {
      if (decision.leaves()) {
         techniques.computeIfAbsent(key.operation(), operation -> new LinkedHashSet<>())
               .add(new TechniqueCode(provenance.technique()));
      }
   }

   OperationCoverage coverageOf(OperationKey operation) {
      return new OperationCoverage(operation, List.copyOf(techniques.getOrDefault(operation, Set.of())));
   }
}
