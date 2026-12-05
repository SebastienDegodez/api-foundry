package io.github.qa.foundry.application.contract.port;

import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.List;
import java.util.Optional;

/**
 * The last audit of each contract of a team space, in the order they ran, and
 * the repository its git audits were read from (none before a repository was
 * read), read together so that a git audit is always checked against the
 * repository it came from (E1.9, §11 Isolation).
 */
public record AuditsKept(List<ContractAudited> audits, Optional<RepositoryName> readFrom) {
   public AuditsKept {
      audits = List.copyOf(audits);
   }
}
