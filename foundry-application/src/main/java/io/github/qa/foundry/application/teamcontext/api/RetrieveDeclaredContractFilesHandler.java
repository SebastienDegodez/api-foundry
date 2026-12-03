package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import java.util.Optional;

/**
 * Handles {@link RetrieveDeclaredContractFiles} from the caller's own team
 * folder (§11 Isolation): none before a first launch, or for a team space
 * configured in its repository.
 */
public final class RetrieveDeclaredContractFilesHandler {
   private final TeamSetups setups;

   public RetrieveDeclaredContractFilesHandler(TeamSetups setups) {
      this.setups = setups;
   }

   public Optional<DeclaredContractFiles> handle(RetrieveDeclaredContractFiles query) {
      return setups.setup(query.teamSpaceId())
            .map(setup -> new DeclaredContractFiles(setup.contracts().repository(), setup.contracts().files()));
   }
}
