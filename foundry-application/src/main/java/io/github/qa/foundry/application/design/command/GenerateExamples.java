package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.Technique;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Objects;

/**
 * Command: design the examples of a contract with the selected techniques
 * (nominal, declared errors and one negative per constraint, boundary values,
 * equivalence partitions) and submit them for review (E1.2, E1.5, E1.8, E1.12,
 * E1.17), taking again the AI outputs already written unless a person asks for
 * new ones (E1.7).
 */
public record GenerateExamples(String proposalId, TeamSpaceId teamSpaceId, ContractDocument contract,
      List<Technique> techniques, AiRegeneration aiRegeneration) {
   /**
    * The selected techniques, in order; none selected means the standard ones:
    * nominal, then the declared errors and their negatives.
    */
   public GenerateExamples {
      techniques = techniques.isEmpty() ? Technique.standard() : List.copyOf(techniques);
      Objects.requireNonNull(aiRegeneration, "aiRegeneration");
   }

   /** The written AI outputs taken again. */
   public GenerateExamples(String proposalId, TeamSpaceId teamSpaceId, ContractDocument contract,
         List<Technique> techniques) {
      this(proposalId, teamSpaceId, contract, techniques, AiRegeneration.NOT_REQUESTED);
   }

   /** No technique selected: the standard techniques. */
   public GenerateExamples(String proposalId, TeamSpaceId teamSpaceId, ContractDocument contract) {
      this(proposalId, teamSpaceId, contract, List.of());
   }
}
