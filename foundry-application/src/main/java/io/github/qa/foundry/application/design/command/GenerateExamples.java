package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.Technique;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Command: design the examples of a contract with the selected techniques and
 * submit them for review (E1.2, E1.5, E1.8, E1.12).
 */
public record GenerateExamples(String proposalId, TeamSpaceId teamSpaceId, ContractDocument contract,
      List<Technique> techniques) {
   /** The selected techniques, in order; none selected means nominal alone. */
   public GenerateExamples {
      techniques = techniques.isEmpty() ? List.of(Technique.NOMINAL) : List.copyOf(techniques);
   }

   /** No technique selected: the nominal examples alone. */
   public GenerateExamples(String proposalId, TeamSpaceId teamSpaceId, ContractDocument contract) {
      this(proposalId, teamSpaceId, contract, List.of());
   }
}
