package io.github.qa.foundry.application.contract.port;

import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Optional;

/**
 * Gateway: « Keep the last audit of each contract of this team space, and the
 * repository its git contracts were read from; give me them back. » (E1.9, §11
 * Isolation)
 */
public interface ContractAudits {
   /**
    * The audits of this source in this team space become these: an audit of the
    * source that is not among them — a contract deleted, a repository no longer
    * bound — is forgotten, its findings no longer listed nor downloadable. For the
    * git source, the repository they were read from replaces the previous one at
    * the same time (none: no repository was read); other sources pass none and
    * leave it unchanged.
    */
   void replace(TeamSpaceId teamSpaceId, SourceKind source, Optional<RepositoryName> readFrom,
         List<ContractAudited> audited);

   /**
    * The last audit of each contract of this team space, in the order they ran.
    */
   List<ContractAudited> of(TeamSpaceId teamSpaceId);

   /**
    * The repository the git audits of this team space were read from; none before
    * a repository was read.
    */
   Optional<RepositoryName> readFrom(TeamSpaceId teamSpaceId);
}
