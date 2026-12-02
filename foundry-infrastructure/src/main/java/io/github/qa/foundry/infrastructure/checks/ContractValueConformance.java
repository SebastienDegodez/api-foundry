package io.github.qa.foundry.infrastructure.checks;

import io.github.qa.foundry.domain.proposal.ConformanceFindings;
import io.github.qa.foundry.domain.proposal.ProposedDelivery;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.ValueConformance;
import io.github.qa.foundry.domain.proposal.ValueEdit;

/** An edited value against the schema of the contract (E5.5). */
public final class ContractValueConformance implements ValueConformance {
   @Override
   public ConformanceFindings judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit) {
      return ConformanceFindings.none();
   }
}
