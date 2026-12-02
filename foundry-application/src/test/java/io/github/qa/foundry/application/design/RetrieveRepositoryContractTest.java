package io.github.qa.foundry.application.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.design.port.RepositoryContractNotFound;
import io.github.qa.foundry.application.design.query.RetrieveRepositoryContract;
import io.github.qa.foundry.application.design.query.RetrieveRepositoryContractHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * {@code RetrieveRepositoryContract} answers the contract file a branch holds,
 * and refuses a file the repository does not hold, naming its location, so that
 * the entry point says which path, branch and repository (E1.1,
 * {@code RepositoryContractNotFound}).
 */
class RetrieveRepositoryContractTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final ContractLocation OPENAPI = ContractLocation.of(Forge.GITHUB, "payments/order-api", "main",
         "openapi.yaml");
   private static final ContractDocument ORDER_CONTRACT = new ContractDocument("openapi.yaml", "openapi: 3.0.3");
   private static final RepositoryAccess PAYMENTS_ONLY = new RepositoryAccess(teamSpace -> new AllowedRepositories(
         PAYMENTS.equals(teamSpace) ? List.of(OPENAPI.branch().repository()) : List.of()));
   private static final RetrieveRepositoryContractHandler RETRIEVE = new RetrieveRepositoryContractHandler(
         location -> Optional.ofNullable(Map.of(OPENAPI, ORDER_CONTRACT).get(location)), PAYMENTS_ONLY);

   @Test
   void theFileTheBranchHoldsIsAnsweredUnchanged() {
      assertEquals(ORDER_CONTRACT, RETRIEVE.handle(new RetrieveRepositoryContract(PAYMENTS, OPENAPI)));
   }

   @Test
   void aRepositoryTheTeamSpaceDoesNotAllowIsRefusedAsAnAbsentFileWithoutAskingTheForge() {
      List<ContractLocation> asked = new ArrayList<>();
      RetrieveRepositoryContractHandler retrieve = new RetrieveRepositoryContractHandler(location -> {
         asked.add(location);
         return Optional.of(ORDER_CONTRACT);
      }, PAYMENTS_ONLY);

      RepositoryContractNotFound refusal = assertThrows(RepositoryContractNotFound.class,
            () -> retrieve.handle(new RetrieveRepositoryContract(new TeamSpaceId("claims-team"), OPENAPI)));

      assertEquals(OPENAPI, refusal.location());
      assertEquals(List.of(), asked, "the forge is not asked");
   }

   @Test
   void aFileTheBranchDoesNotHoldIsRefusedWithItsLocation() {
      ContractLocation absent = ContractLocation.of(Forge.GITHUB, "payments/order-api", "main", "absent.yaml");

      RepositoryContractNotFound refusal = assertThrows(RepositoryContractNotFound.class,
            () -> RETRIEVE.handle(new RetrieveRepositoryContract(PAYMENTS, absent)));

      assertEquals(absent, refusal.location());
   }
}
