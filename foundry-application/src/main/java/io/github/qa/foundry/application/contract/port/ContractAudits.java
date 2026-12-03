package io.github.qa.foundry.application.contract.port;

import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.contract.SourceKind;
import java.util.List;

/**
 * Gateway: « Keep the last audit of each contract of this team space; give me
 * them back. » (E1.9, §11 Isolation)
 */
public interface ContractAudits {
   /**
    * The audits of this source in this team space become these: an audit of the
    * source that is not among them — a contract deleted, a repository no longer
    * bound — is forgotten, its findings no longer listed nor downloadable.
    */
   void replace(TeamSpaceId teamSpaceId, SourceKind source, List<ContractAudited> audited);

   /**
    * The last audit of each contract of this team space, in the order they ran.
    */
   List<ContractAudited> of(TeamSpaceId teamSpaceId);
}
