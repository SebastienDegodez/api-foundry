package io.github.qa.foundry.application.contract.port;

import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Gateway: « Keep the last audit of each contract of this team space; give me
 * them back. » (E1.9, §11 Isolation)
 */
public interface ContractAudits {
   /** Replaces the previous audit of the same contract key in this team space. */
   void record(TeamSpaceId teamSpaceId, ContractAudited audited);

   /**
    * The last audit of each contract of this team space, in the order they ran.
    */
   List<ContractAudited> of(TeamSpaceId teamSpaceId);
}
