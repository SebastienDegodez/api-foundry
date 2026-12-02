package io.github.qa.foundry.app.github;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryUnavailable;
import io.github.qa.foundry.application.proposal.port.ForgePermissionMissing;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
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
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.BranchName;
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
   private static final RepositoryBranch MAIN = RepositoryBranch.of("payments/order-api", "main");
   private static final PullRequestText REVIEWED = new PullRequestText("foundry: examples for Order API 1.3",
         "Exemples relus par Karim.");

   @Test
   void readsTheContractFileAsTheBranchHoldsIt() throws IOException {
      ContractDocument contract = contracts()
            .contractAt(ContractLocation.of("payments/order-api", "main", "openapi.yaml")).orElseThrow();

      assertEquals("openapi.yaml", contract.name());
      assertEquals(Files.readString(ReferenceDatasets.path("reference/order-api-1.3-microcks/order-api-1.3.yaml"),
            StandardCharsets.UTF_8), contract.content());
   }

   @Test
   void findsNoFileAbsentFromTheBranchNorInARepositoryTheAppIsNotInstalledOn() {
      assertTrue(contracts().contractAt(ContractLocation.of("payments/order-api", "main", "absent.yaml")).isEmpty());
      assertTrue(contracts().contractAt(ContractLocation.of("payments/unknown-api", "main", "openapi.yaml")).isEmpty());
   }

   @Test
   void opensThePullRequestOfTheSnapshotFromItsOwnBranch() {
      OpenedPullRequest opened = pullRequests().open(delivery(MAIN, "order-api-1.3", REVIEWED));

      assertEquals(URI.create("https://github.com/payments/order-api/pull/42"), opened.address());
      assertEquals(new BranchName("foundry/order-api-1.3"), opened.branch());
   }

   @Test
   void refusesABranchThatAlreadyExists() {
      PullRequestBranchExists refusal = assertThrows(PullRequestBranchExists.class,
            () -> pullRequests().open(delivery(MAIN, "order-api-1.3-taken", REVIEWED)));

      assertEquals(new BranchName("foundry/order-api-1.3-taken"), refusal.branch());
   }

   @Test
   void namesTheMissingPermissionWithoutWriting() {
      RepositoryBranch readOnly = RepositoryBranch.of("payments/order-api-read-only", "main");

      ForgePermissionMissing refusal = assertThrows(ForgePermissionMissing.class,
            () -> pullRequests().open(delivery(readOnly, "order-api-1.3", REVIEWED)));

      assertEquals("contents:write", refusal.permission());
   }

   @Test
   void refusesABaseBranchOrARepositoryItCannotReach() {
      RepositoryBranch develop = RepositoryBranch.of("payments/order-api", "develop");
      RepositoryBranch unknown = RepositoryBranch.of("payments/unknown-api", "main");

      assertEquals(develop, assertThrows(ForgeRepositoryNotFound.class,
            () -> pullRequests().open(delivery(develop, "order-api-1.3", REVIEWED))).base());
      assertEquals(unknown, assertThrows(ForgeRepositoryNotFound.class,
            () -> pullRequests().open(delivery(unknown, "order-api-1.3", REVIEWED))).base());
   }

   @Test
   void aGitHubThatDoesNotAnswerIsUnavailable() {
      GitHubAccess silent = GitHubAccess.of(URI.create("http://localhost:1"), TIMEOUT, key());

      assertThrows(RepositoryUnavailable.class,
            () -> silent.contracts().contractAt(ContractLocation.of("payments/order-api", "main", "openapi.yaml")));
      assertThrows(ForgeUnavailable.class, () -> silent.pullRequests().open(delivery(MAIN, "order-api-1.3", REVIEWED)));
   }

   @Test
   void withoutAGitHubAppNothingIsReachable() {
      GitHubAccess none = GitHubAccess.none();

      assertThrows(RepositoryUnavailable.class,
            () -> none.contracts().contractAt(ContractLocation.of("payments/order-api", "main", "openapi.yaml")));
      assertThrows(ForgeUnavailable.class, () -> none.pullRequests().open(delivery(MAIN, "order-api-1.3", REVIEWED)));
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

   private static PullRequestDelivery delivery(RepositoryBranch base, String stem, PullRequestText text) {
      ProposedContent content = new ProposedContent(
            new ProposalSubject(ApiIdentity.of("Order API", "1.3"), new FileStem(stem)),
            new ProposedFiles(List.of(new ProposedFile("examples/order-api-1.3.examples.yaml", "kind: APIExamples"))),
            new CoverageReport(List.of()));
      return new PullRequestDelivery(base, new ApprovedSnapshot(new DeliveryContent(content, text)));
   }
}
