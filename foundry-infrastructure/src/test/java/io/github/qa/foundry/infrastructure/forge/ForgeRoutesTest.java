package io.github.qa.foundry.infrastructure.forge;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryUnavailable;
import io.github.qa.foundry.application.proposal.port.ForgeUnavailable;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.proposal.ApprovedSnapshot;
import io.github.qa.foundry.domain.proposal.CoverageReport;
import io.github.qa.foundry.domain.proposal.DeliveryContent;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import java.net.URI;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * A repository is reached by the gateway of its forge (E1.1, E1.5); a forge
 * without one is unavailable, naming it.
 */
class ForgeRoutesTest {
   private static final ContractLocation ON_GITHUB = ContractLocation.of(Forge.GITHUB, "payments/order-api", "main",
         "openapi.yaml");
   private static final ContractLocation ON_AZURE_DEVOPS = ContractLocation.of(Forge.AZURE_DEVOPS,
         "contoso/Payments/order-api", "main", "openapi.yaml");

   @Test
   void readsAContractWithTheGatewayOfItsRepositorysForge() {
      ForgeRoutes routes = new ForgeRoutes(
            Map.of(Forge.GITHUB, named("github"), Forge.AZURE_DEVOPS, named("azure-devops")), Map.of());

      assertEquals("github", routes.contractAt(ON_GITHUB).orElseThrow().content());
      assertEquals("azure-devops", routes.contractAt(ON_AZURE_DEVOPS).orElseThrow().content());
   }

   @Test
   void opensAPullRequestWithTheGatewayOfItsBaseRepositorysForge() {
      ForgeRoutes routes = new ForgeRoutes(Map.of(), Map.of(Forge.GITHUB, opening("https://github.example/1"),
            Forge.AZURE_DEVOPS, opening("https://dev.azure.example/1")));

      assertEquals(URI.create("https://github.example/1"),
            routes.open(delivery(RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main"))).address());
      assertEquals(URI.create("https://dev.azure.example/1"), routes
            .open(delivery(RepositoryBranch.of(Forge.AZURE_DEVOPS, "contoso/Payments/order-api", "main"))).address());
   }

   @Test
   void aForgeWithoutGatewayIsUnavailable() {
      ForgeRoutes routes = new ForgeRoutes(Map.of(Forge.GITHUB, named("github")),
            Map.of(Forge.GITHUB, opening("https://github.example/1")));

      assertEquals(Forge.AZURE_DEVOPS,
            assertThrows(RepositoryUnavailable.class, () -> routes.contractAt(ON_AZURE_DEVOPS)).forge());
      assertEquals(Forge.AZURE_DEVOPS, assertThrows(ForgeUnavailable.class,
            () -> routes.open(delivery(RepositoryBranch.of(Forge.AZURE_DEVOPS, "contoso/Payments/order-api", "main"))))
            .forge());
   }

   private static RepositoryContracts named(String content) {
      return location -> Optional.of(new ContractDocument(location.path().value(), content));
   }

   private static PullRequestForge opening(String address) {
      return delivery -> new OpenedPullRequest(URI.create(address), delivery.branch());
   }

   private static PullRequestDelivery delivery(RepositoryBranch base) {
      ProposedContent content = new ProposedContent(
            new ProposalSubject(ApiIdentity.of("Order API", "1.3"), new FileStem("order-api-1.3")),
            new ProposedFiles(List.of()), new CoverageReport(List.of()));
      return PullRequestDelivery.of(base, new ProposalId("7f3a9c2e"), new ApprovedSnapshot(
            new DeliveryContent(content, new PullRequestText("foundry: examples for Order API 1.3", ""))));
   }
}
