package io.github.qa.foundry.app.github;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryUnavailable;
import io.github.qa.foundry.application.proposal.port.ForgePermissionMissing;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.ForgeRulesRefused;
import io.github.qa.foundry.application.proposal.port.ForgeUnavailable;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestBranchExists;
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
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.infrastructure.github.GitHubAccess;
import io.github.qa.foundry.infrastructure.github.GitHubAppKey;
import java.io.IOException;
import java.net.URI;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.time.Duration;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The GitHub connector (E1.1, E1.5) against GitHub simulated by a real Microcks
 * in a container ({@link GitHubSimulation}, PRD §11 Tests): the file read is
 * the one the branch holds, the pull request is opened with the frozen title
 * and body, and every refusal GitHub gives is told by its name. Needs Docker
 * (Testcontainers).
 */
class GitHubConnectorIT {
   private static final Duration TIMEOUT = Duration.ofSeconds(5);
   private static final RepositoryBranch MAIN = RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main");
   private static final String EXAMPLES = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n"
         + "  name: Order API\n  version: '1.3'\noperations: {}\n";
   private static final PullRequestText REVIEWED = new PullRequestText("foundry: examples for Order API 1.3",
         "Exemples relus par Karim.");

   @Test
   void readsTheContractFileAsTheBranchHoldsIt() throws IOException {
      ContractDocument contract = contracts()
            .contractAt(ContractLocation.of(Forge.GITHUB, "payments/order-api", "main", "openapi.yaml")).orElseThrow();

      assertEquals("openapi.yaml", contract.name());
      assertEquals(Files.readString(ReferenceDatasets.path("reference/order-api-1.3-microcks/order-api-1.3.yaml"),
            StandardCharsets.UTF_8), contract.content());
   }

   @Test
   void findsNoFileAbsentFromTheBranchNorInARepositoryTheAppIsNotInstalledOn() {
      assertTrue(contracts().contractAt(ContractLocation.of(Forge.GITHUB, "payments/order-api", "main", "absent.yaml"))
            .isEmpty());
      assertTrue(contracts()
            .contractAt(ContractLocation.of(Forge.GITHUB, "payments/unknown-api", "main", "openapi.yaml")).isEmpty());
   }

   @Test
   void opensThePullRequestOfTheSnapshotFromItsOwnBranch() {
      OpenedPullRequest opened = pullRequests().open(delivery(MAIN, "7f3a9c2e-41d0", REVIEWED));

      assertEquals(URI.create("https://github.com/payments/order-api/pull/42"), opened.address());
      assertEquals(new BranchName("foundry/order-api-1.3-7f3a9c2e"), opened.branch());
   }

   @Test
   void refusesABranchThatAlreadyExists() {
      PullRequestBranchExists refusal = assertThrows(PullRequestBranchExists.class,
            () -> pullRequests().open(delivery(MAIN, "taken", REVIEWED)));

      assertEquals(new BranchName("foundry/order-api-1.3-taken"), refusal.branch());
   }

   @Test
   void tellsABranchTheRepositoryRulesRefuseApartFromOneThatExists() {
      ForgeRulesRefused refusal = assertThrows(ForgeRulesRefused.class,
            () -> pullRequests().open(delivery(MAIN, "guarded", REVIEWED)));

      assertEquals(new BranchName("foundry/order-api-1.3-guarded"), refusal.branch());
   }

   @Test
   void deletesTheBranchOfAPullRequestGitHubDoesNotOpen() {
      long before = GitHubSimulation.settledCalls();

      assertThrows(ForgeUnavailable.class, () -> pullRequests().open(delivery(MAIN, "unopened", REVIEWED)));

      // installation, token, base head, base commit, tree, commit, branch, pull
      // request, then the branch deleted
      assertEquals(before + 9, GitHubSimulation.settledCalls(), "the branch left behind is deleted");
   }

   @Test
   void sendsNothingTheSimulatedGitHubDoesNotExpect() {
      PullRequestText otherTitle = new PullRequestText("foundry: other title", "Exemples relus par Karim.");

      assertThrows(ForgeUnavailable.class, () -> pullRequests().open(delivery(MAIN, "7f3a9c2e", otherTitle)));
   }

   @Test
   void namesTheMissingPermissionWithoutWriting() {
      RepositoryBranch readOnly = RepositoryBranch.of(Forge.GITHUB, "payments/order-api-read-only", "main");

      ForgePermissionMissing refusal = assertThrows(ForgePermissionMissing.class,
            () -> pullRequests().open(delivery(readOnly, "7f3a9c2e", REVIEWED)));

      assertEquals("contents:write", refusal.permission());
   }

   @Test
   void refusesABaseBranchOrARepositoryItCannotReach() {
      RepositoryBranch develop = RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "develop");
      RepositoryBranch unknown = RepositoryBranch.of(Forge.GITHUB, "payments/unknown-api", "main");

      assertEquals(develop, assertThrows(ForgeRepositoryNotFound.class,
            () -> pullRequests().open(delivery(develop, "7f3a9c2e", REVIEWED))).base());
      assertEquals(unknown, assertThrows(ForgeRepositoryNotFound.class,
            () -> pullRequests().open(delivery(unknown, "7f3a9c2e", REVIEWED))).base());
   }

   @Test
   void aGitHubThatDoesNotAnswerIsUnavailable() {
      GitHubAccess silent = GitHubAccess.of(URI.create("http://localhost:1"), TIMEOUT, key());

      assertThrows(RepositoryUnavailable.class, () -> silent.contracts()
            .contractAt(ContractLocation.of(Forge.GITHUB, "payments/order-api", "main", "openapi.yaml")));
      assertThrows(ForgeUnavailable.class, () -> silent.pullRequests().open(delivery(MAIN, "7f3a9c2e", REVIEWED)));
   }

   @Test
   void withoutAGitHubAppNothingIsReachable() {
      GitHubAccess none = GitHubAccess.none();

      assertThrows(RepositoryUnavailable.class, () -> none.contracts()
            .contractAt(ContractLocation.of(Forge.GITHUB, "payments/order-api", "main", "openapi.yaml")));
      assertThrows(ForgeUnavailable.class, () -> none.pullRequests().open(delivery(MAIN, "7f3a9c2e", REVIEWED)));
   }

   private static RepositoryContracts contracts() {
      return access().contracts();
   }

   private static PullRequestForge pullRequests() {
      return access().pullRequests();
   }

   private static GitHubAccess access() {
      return GitHubAccess.of(GitHubSimulation.url(), TIMEOUT, key());
   }

   private static GitHubAppKey key() {
      return GitHubAppKey.fromFile(GitHubSimulation.APP_ID, GitHubAppKeys.pkcs1File());
   }

   private static PullRequestDelivery delivery(RepositoryBranch base, String proposal, PullRequestText text) {
      ProposedContent content = new ProposedContent(
            new ProposalSubject(ApiIdentity.of("Order API", "1.3"), new FileStem("order-api-1.3")),
            new ProposedFiles(List.of(new ProposedFile("examples/order-api-1.3.examples.yaml", EXAMPLES))),
            new CoverageReport(List.of()));
      return PullRequestDelivery.of(base, new ProposalId(proposal),
            new ApprovedSnapshot(new DeliveryContent(content, text)));
   }
}
