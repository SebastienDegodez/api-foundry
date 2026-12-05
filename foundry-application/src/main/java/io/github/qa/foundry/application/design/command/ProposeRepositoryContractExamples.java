package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.design.Technique;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Command: propose the examples of the contract a repository branch holds
 * (E1.1), with these techniques, as the proposal of this identifier.
 */
public record ProposeRepositoryContractExamples(String proposalId, TeamSpaceId teamSpaceId, ContractLocation location,
      List<Technique> techniques, AiRegeneration aiRegeneration) {
   public ProposeRepositoryContractExamples {
      techniques = List.copyOf(techniques);
   }

   /** The written AI outputs taken again (E1.7). */
   public ProposeRepositoryContractExamples(String proposalId, TeamSpaceId teamSpaceId, ContractLocation location,
         List<Technique> techniques) {
      this(proposalId, teamSpaceId, location, techniques, AiRegeneration.NOT_REQUESTED);
   }
}
