package io.github.qa.foundry.app.github;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryUnavailable;
import io.github.qa.foundry.application.proposal.port.ForgeMergeOutcome;
import io.github.qa.foundry.application.proposal.port.ForgeMergeResult;
import io.github.qa.foundry.application.proposal.port.ForgePermissionMissing;
import io.github.qa.foundry.application.proposal.port.ForgePullRequestStatus;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.MergeReadiness;
import io.github.qa.foundry.application.proposal.port.PullRequestMerges;
import io.github.qa.foundry.application.proposal.port.ForgeRulesRefused;
import io.github.qa.foundry.application.proposal.port.ForgeUnavailable;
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
import io.github.qa.foundry.domain.proposal.PullRequestBranches;
import java.util.Optional;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.domain.proposal.MergeCommit;
import io.github.qa.foundry.domain.proposal.PullRequestPin;
import io.github.qa.foundry.domain.proposal.PullRequestLocation;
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
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Test;

/**
 * The GitHub connector (E1.1, E1.5) against GitHub simulated by a real Microcks
 * in a container ({@link GitHubSimulation}, PRD §11 Tests): the file read is
 * the one the branch holds, the pull request is opened with the frozen title
 * and body, and every refusal GitHub gives is told by its name. Needs Docker
 * (Testcontainers).
 */
class GitHubConnectorIT {
   private static final String PUSHED = "8d2f3b6c4e5a7f9b1c3d4e5f6a7b8c9d0e1f2a3b";
   private static final Duration TIMEOUT = Duration.ofSeconds(5);
   private static final RepositoryBranch MAIN = RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main");
   private static final String EXAMPLES = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n"
         + "  name: Order API\n  version: '1.3'\noperations: {}\n";
   private static final PullRequestText REVIEWED = new PullRequestText("foundry: examples for Order API 1.3",
         "Exemples relus par Karim.");

   // A class before this one may have pushed to main of the shared simulation.
   @BeforeAll
   static void giveMainItsContractBack() {
      GitHubSimulation.reset();
   }

   @Test
   void readsTheContractFileAsTheBranchHoldsIt() throws IOException {
      ContractDocument contract = contracts()
            .contractAt(ContractLocation.of(Forge.GITHUB, "payments/order-api", "main", "openapi.yaml")).orElseThrow();

      assertEquals("openapi.yaml", contract.name());
      assertEquals(Files.readString(ReferenceDatasets.path("reference/order-api-1.3-microcks/order-api-1.3.yaml"),
            StandardCharsets.UTF_8), contract.content());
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

   @Test
   void opensThePullRequestPinnedByItsNumberAndTheCommitFoundryPushed() {
      OpenedPullRequest opened = pullRequests().open(delivery(MAIN, "7f3a9c2e", REVIEWED));

      assertEquals(Optional.of(new PullRequestPin("42", new MergeCommit(PUSHED))), opened.pin());
   }

   @Test
   void readsAReadyPullRequestByItsNumberThenMergesItWithTheCommitFoundryPushed() {
      PullRequestMerges merges = access().merges();
      PullRequestLocation pullRequest = pinned(MAIN, "42", PUSHED);

      assertEquals(new ForgePullRequestStatus("42", PUSHED, MergeReadiness.READY, "clean"),
            merges.statusOf(pullRequest));
      assertEquals(new ForgeMergeResult(ForgeMergeOutcome.MERGED, "9f8e7d6c5b4a39281706f5e4d3c2b1a098765432"),
            merges.merge(pullRequest));
   }

   @Test
   void tellsAPullRequestThatWaitsIsInConflictClosedOrMergedAlready() {
      PullRequestMerges merges = access().merges();

      assertEquals(MergeReadiness.WAITING, merges.statusOf(pinned(MAIN, "51", PUSHED)).readiness());
      assertEquals(new ForgePullRequestStatus("52", PUSHED, MergeReadiness.BLOCKED, "dirty"),
            merges.statusOf(pinned(MAIN, "52", PUSHED)));
      assertEquals(new ForgePullRequestStatus("56", PUSHED, MergeReadiness.CLOSED, "closed"),
            merges.statusOf(pinned(MAIN, "56", PUSHED)));
      assertEquals(
            new ForgePullRequestStatus("57", PUSHED, MergeReadiness.MERGED, "9f8e7d6c5b4a39281706f5e4d3c2b1a098765432"),
            merges.statusOf(pinned(MAIN, "57", PUSHED)));
   }

   @Test
   void tellsAPullRequestWhoseBaseIsNoLongerTheBranchFoundryOpenedItOnRetargeted() {
      PullRequestMerges merges = access().merges();

      assertEquals(new ForgePullRequestStatus("58", PUSHED, MergeReadiness.RETARGETED, "release/1.x"),
            merges.statusOf(pinned(MAIN, "58", PUSHED)));
      assertEquals(new ForgePullRequestStatus("42", PUSHED, MergeReadiness.RETARGETED, "main"), merges
            .statusOf(pinned(RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "release/1.x"), "42", PUSHED)));
   }

   @Test
   void readsTheCommitPushedOnTheBranchAfterFoundrysAsItsHead() {
      assertEquals(
            new ForgePullRequestStatus("55", "c3d4e5f6a7b8c9d0e1f2a3b4c5d6e7f8a9b0c1d2", MergeReadiness.READY, "clean"),
            access().merges().statusOf(pinned(MAIN, "55", PUSHED)));
   }

   @Test
   void aMergeGitHubRefusesOrWhoseHeadMovedIsNotMerged() {
      PullRequestMerges merges = access().merges();

      assertEquals(
            new ForgeMergeResult(ForgeMergeOutcome.REFUSED,
                  "At least 1 approving review is required by reviewers with write access."),
            merges.merge(pinned(MAIN, "53", PUSHED)));
      assertEquals(ForgeMergeOutcome.MOVED, merges.merge(pinned(MAIN, "54", PUSHED)).outcome());
   }

   @Test
   void aMergeOfAnotherHeadThanTheCommitFoundryPushedIsNeverAccepted() {
      assertEquals(ForgeMergeOutcome.REFUSED,
            access().merges().merge(pinned(MAIN, "42", "0000000000000000000000000000000000000000")).outcome());
   }

   @Test
   void readsNoPullRequestOfARepositoryTheAppCannotWriteOrDoesNotReach() {
      RepositoryBranch readOnly = RepositoryBranch.of(Forge.GITHUB, "payments/order-api-read-only", "main");
      RepositoryBranch unknown = RepositoryBranch.of(Forge.GITHUB, "payments/unknown-api", "main");

      assertThrows(ForgePermissionMissing.class, () -> access().merges().statusOf(pinned(readOnly, "42", PUSHED)));
      assertThrows(ForgeRepositoryNotFound.class, () -> access().merges().statusOf(pinned(unknown, "42", PUSHED)));
      assertThrows(ForgeUnavailable.class, () -> GitHubAccess.none().merges().statusOf(pinned(MAIN, "42", PUSHED)));
   }

   private static PullRequestLocation pinned(RepositoryBranch base, String number, String head) {
      return new PullRequestLocation(new PullRequestBranches(base, new BranchName("foundry/order-api-1.3-7f3a9c2e")),
            URI.create("https://github.com/payments/order-api/pull/" + number),
            new PullRequestPin(number, new MergeCommit(head)));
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
