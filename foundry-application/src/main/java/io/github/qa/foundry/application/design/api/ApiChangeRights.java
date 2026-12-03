package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.design.port.ImportedApiNotFound;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ApiOwner;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Optional;

/**
 * Whether a team space may propose examples of a contract it brings itself (an
 * uploaded file, a contract with its Gherkin scenarios), under the API
 * ownership rule (§11 Isolation): when Microcks holds the API the contract
 * describes, only a team its owner admits proposes them
 * ({@code ApiOwnedByAnotherTeam}). An API Microcks does not hold is the team's
 * own file. A Microcks that does not answer does not stop a file from being
 * proposed: Foundry also works without Microcks (E1.1), and the pull request of
 * the proposal is checked against the owner of its repository anyway.
 */
public final class ApiChangeRights {
   private final ApiOwnership ownership;
   private final ContractReader reader;

   public ApiChangeRights(ApiOwnership ownership, ContractReader reader) {
      this.ownership = ownership;
      this.reader = reader;
   }

   public void requireChangeOf(TeamSpaceId teamSpaceId, ContractDocument contract) {
      ApiIdentity api = reader.read(contract).api();
      knownOwner(api).ifPresent(owner -> owner.requireChangeBy(teamSpaceId, api));
   }

   private Optional<ApiOwner> knownOwner(ApiIdentity api) {
      try {
         return Optional.of(ownership.ofImported(api));
      } catch (ImportedApiNotFound | MicrocksUnavailable unknown) {
         return Optional.empty();
      }
   }
}
