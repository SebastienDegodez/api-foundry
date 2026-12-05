package io.github.qa.foundry.app.azuredevops;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryFiles;
import io.github.qa.foundry.application.design.port.RepositoryUnavailable;
import io.github.qa.foundry.application.proposal.port.ForgeMergeOutcome;
import io.github.qa.foundry.application.proposal.port.ForgeMergeResult;
import io.github.qa.foundry.application.proposal.port.ForgePermissionMissing;
import io.github.qa.foundry.application.proposal.port.ForgePullRequestStatus;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.ForgeRulesRefused;
import io.github.qa.foundry.application.proposal.port.ForgeUnavailable;
import io.github.qa.foundry.application.proposal.port.MergeReadiness;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestBranchExists;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.PullRequestMerges;
import io.github.qa.foundry.application.proposal.port.PullRequestRefused;
import io.github.qa.foundry.application.proposal.port.TeamFolderOutdated;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.proposal.ApprovedSnapshot;
import io.github.qa.foundry.domain.proposal.CoverageReport;
import io.github.qa.foundry.domain.proposal.DeliveryContent;
import io.github.qa.foundry.domain.proposal.DocumentPath;
import io.github.qa.foundry.domain.proposal.FileRevision;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.PullRequestBodyTooLong;
import io.github.qa.foundry.domain.proposal.PullRequestBranches;
import java.util.Optional;
import io.github.qa.foundry.domain.proposal.MergeCommit;
import io.github.qa.foundry.domain.proposal.PullRequestPin;
import io.github.qa.foundry.domain.proposal.PullRequestLocation;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.RevisedFile;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.infrastructure.azuredevops.AzureDevOpsAccess;
import io.github.qa.foundry.infrastructure.azuredevops.AzureDevOpsToken;
import java.io.IOException;
import java.net.URI;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.util.ArrayList;
import java.util.List;
import java.util.logging.Handler;
import java.util.logging.Level;
import java.util.logging.LogRecord;
import java.util.logging.Logger;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * The Azure DevOps connector (E1.1, E1.5) against Azure DevOps simulated by a
 * real Microcks in a container ({@link AzureDevOpsSimulation}, PRD §11 Tests):
 * the file read is the one the branch holds, the pull request is opened from
 * one push of the approved snapshot with the frozen title and description, or
 * of a team folder change only on a base holding its file as Foundry read it,
 * the rights are evaluated before any write, and every refusal Azure DevOps
 * gives is told by its name. The simulation's JS dispatchers check every
 * request (its token, path, query and body): an accepted answer proves what
 * Foundry sent, and the calls Microcks counts prove what it did not send. Needs
 * Docker (Testcontainers).
 */
class AzureDevOpsConnectorIT {
   private static final Duration TIMEOUT = Duration.ofSeconds(5);
   private static final String ORDER_API = "contoso/Payments/order-api";
   private static final String PUSHED = "8d2f3b6c4e5a7f9b1c3d4e5f6a7b8c9d0e1f2a3b";
   private static final RepositoryBranch MAIN = RepositoryBranch.of(Forge.AZURE_DEVOPS, ORDER_API, "main");
   private static final String EXAMPLES = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n"
         + "  name: Order API\n  version: '1.3'\noperations: {}\n";
   private static final ProposedFile EXAMPLES_FILE = new ProposedFile("examples/order-api-1.3.examples.yaml", EXAMPLES);
   private static final PullRequestText REVIEWED = new PullRequestText("foundry: examples for Order API 1.3",
         "Exemples relus par Karim.");
   private static final String CODE_WRITE = "Code (Read & Write)";
   private static final Path TEAM_FOLDER = Path.of("src/test/resources/team-spaces/payments-qa-team/.foundry");
   private static final PullRequestText TEAM_FOLDER_CHANGE = new PullRequestText("Modifier .foundry/config.yaml",
         "Modifié dans Foundry par claire : 1 ligne ajoutée, 1 retirée.");

   // AC-01 — the contract file as the branch holds it
   @Test
   void readsTheContractFileAsTheBranchHoldsIt() throws IOException {
      ContractDocument contract = contracts()
            .contractAt(ContractLocation.of(Forge.AZURE_DEVOPS, ORDER_API, "main", "openapi.yaml")).orElseThrow();

      assertEquals("openapi.yaml", contract.name());
      assertEquals(Files.readString(ReferenceDatasets.path("reference/order-api-1.3-microcks/order-api-1.3.yaml"),
            StandardCharsets.UTF_8), contract.content());
   }

   @Test
   void readsWithATokenThatMayOnlyReadCode() {
      assertTrue(access(AzureDevOpsSimulation.READ_TOKEN, "pat").contracts()
            .contractAt(ContractLocation.of(Forge.AZURE_DEVOPS, ORDER_API, "main", "openapi.yaml")).isPresent());
   }

   @Test
   void readsNoRepositoryOfAnotherForge() {
      long before = AzureDevOpsSimulation.settledCalls();

      assertTrue(contracts().contractAt(ContractLocation.of(Forge.GITHUB, "payments/order-api", "main", "openapi.yaml"))
            .isEmpty());
      assertEquals(ForgeRepositoryNotFound.class,
            assertThrows(RuntimeException.class, () -> pullRequests().open(
                  delivery(RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main"), "7f3a9c2e", REVIEWED)))
                  .getClass());

      assertEquals(before, AzureDevOpsSimulation.settledCalls(), "Azure DevOps is not asked");
   }

   // The files of a declared repository, as GitHub's tree gives them (E5.6)
   @Test
   void listsTheFilesOfTheBranchWithoutItsFolders() {
      RepositoryFiles files = access(AzureDevOpsSimulation.READ_TOKEN, "pat").files().filesOn(MAIN).orElseThrow();

      assertEquals(List.of(".foundry/config.yaml", "openapi.yaml", "claims/openapi.json", "README.md"), files.paths());
      assertFalse(files.truncated());
   }

   @Test
   void listsNoFileOfABranchThatDoesNotExistNorOfAnotherForge() {
      AzureDevOpsAccess access = access(AzureDevOpsSimulation.WRITE_TOKEN, "pat");

      assertTrue(access.files().filesOn(RepositoryBranch.of(Forge.AZURE_DEVOPS, ORDER_API, "gone")).isEmpty());
      long before = AzureDevOpsSimulation.settledCalls();
      assertTrue(access.files().filesOn(RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main")).isEmpty());
      assertEquals(before, AzureDevOpsSimulation.settledCalls(), "Azure DevOps is not asked");
   }

   @Test
   void aListingTheSimulationDoesNotExpectIsUnavailable() {
      assertThrows(RepositoryUnavailable.class, () -> access(AzureDevOpsSimulation.WRITE_TOKEN, "pat").files()
            .filesOn(RepositoryBranch.of(Forge.AZURE_DEVOPS, ORDER_API, "develop")));
      assertThrows(RepositoryUnavailable.class, () -> AzureDevOpsAccess.none().files().filesOn(MAIN));
   }

   @Test
   void aReadTheSimulationDoesNotExpectIsUnavailable() {
      assertThrows(RepositoryUnavailable.class, () -> contracts()
            .contractAt(ContractLocation.of(Forge.AZURE_DEVOPS, ORDER_API, "develop", "openapi.yaml")));
   }

   // AC-02 — one push of the snapshot on its own branch, then the pull request,
   // with a service principal's bearer token or with a token that may not
   // evaluate its rights
   @ParameterizedTest
   @CsvSource({AzureDevOpsSimulation.BEARER_TOKEN + ", bearer, 5b1d0e7a",
         AzureDevOpsSimulation.CODE_TOKEN + ", pat, 6c7d8e9f"})
   void opensThePullRequestWithABearerTokenOrAPatThatMayNotEvaluateItsRights(String token, String kind,
         String proposal) {
      OpenedPullRequest opened = access(token, kind).pullRequests().open(delivery(MAIN, proposal, REVIEWED));

      assertEquals(new BranchName("foundry/order-api-1.3-" + proposal), opened.branch());
   }

   @Test
   void editsAFileTheBaseHoldsAndAddsTheOthers() {
      ProposedFile contract = new ProposedFile("openapi.yaml", "openapi: 3.0.3\n");

      OpenedPullRequest opened = pullRequests()
            .open(delivery(MAIN, "3c4d5e6f", REVIEWED, List.of(EXAMPLES_FILE, contract)));

      assertEquals(new BranchName("foundry/order-api-1.3-3c4d5e6f"), opened.branch());
   }

   // E5.3 — a team folder change: the base holds .foundry/config.yaml as Foundry
   // read it (same blob), so the one file is edited on its own branch
   @Test
   void opensThePullRequestOfATeamFolderChangeOnABaseHoldingTheFileAsRead() throws IOException {
      String current = Files.readString(TEAM_FOLDER.resolve("config.yaml"), StandardCharsets.UTF_8);
      RevisedFile file = new RevisedFile(new DocumentPath(".foundry/config.yaml"),
            new FileRevision(current, current.replace("confidenceThreshold: 0.80", "confidenceThreshold: 0.90")));

      OpenedPullRequest opened = pullRequests().open(PullRequestDelivery.of(MAIN, file, TEAM_FOLDER_CHANGE));

      assertEquals(URI.create("https://dev.azure.com/contoso/Payments/_git/order-api/pullrequest/42"),
            opened.address());
      assertEquals(file.branch(), opened.branch());
   }

   // E5.3 — the base holds another pastry-names.csv than Foundry's copy: the
   // pull request would revert the lines merged since, so nothing is written
   @Test
   void refusesATeamFolderChangeWhoseFileTheBaseHoldsOtherwiseBeforeAnyWrite() throws IOException {
      String current = Files.readString(TEAM_FOLDER.resolve("dictionaries/pastry-names.csv"), StandardCharsets.UTF_8);
      RevisedFile file = new RevisedFile(new DocumentPath(".foundry/dictionaries/pastry-names.csv"),
            new FileRevision(current, current + "Paris-Brest\n"));
      long before = AzureDevOpsSimulation.settledCalls();

      TeamFolderOutdated refusal = assertThrows(TeamFolderOutdated.class,
            () -> pullRequests().open(PullRequestDelivery.of(MAIN, file, TEAM_FOLDER_CHANGE)));

      assertEquals(".foundry/dictionaries/pastry-names.csv", refusal.path());
      assertEquals(MAIN, refusal.base());
      // repository, rights, base head, the file at the base: no branch, no push
      assertEquals(before + 4, AzureDevOpsSimulation.settledCalls(), "no branch is created, nothing is pushed");
   }

   // taken: repository, rights, base head, the branch found. raced (created by
   // another client meanwhile): repository, rights, base head, branch absent,
   // file absent at base, the creation refused. Either way no push, and a branch
   // Foundry did not create is left untouched
   @ParameterizedTest
   @CsvSource({"taken, 4", "raced, 6"})
   void refusesABranchThatExistsOrIsCreatedMeanwhileWithoutPushingNorTouchingIt(String proposal, long calls) {
      long before = AzureDevOpsSimulation.settledCalls();

      PullRequestBranchExists refusal = assertThrows(PullRequestBranchExists.class,
            () -> pullRequests().open(delivery(MAIN, proposal, REVIEWED)));

      assertEquals(new BranchName("foundry/order-api-1.3-" + proposal), refusal.branch());
      assertEquals(before + calls, AzureDevOpsSimulation.settledCalls(),
            "nothing is pushed, a branch Foundry did not create is left");
   }

   @Test
   void tellsABranchTheRepositoryPoliciesRefuseApartFromOneThatExists() {
      long before = AzureDevOpsSimulation.settledCalls();

      ForgeRulesRefused refusal = assertThrows(ForgeRulesRefused.class,
            () -> pullRequests().open(delivery(MAIN, "guarded", REVIEWED)));

      assertEquals(new BranchName("foundry/order-api-1.3-guarded"), refusal.branch());
      assertEquals(before + 6, AzureDevOpsSimulation.settledCalls(), "the branch is not created: nothing is pushed");
   }

   @Test
   void deletesTheBranchItCreatedWhenThePushIsRefused() {
      long before = AzureDevOpsSimulation.settledCalls();

      List<LogRecord> logged = logged(() -> assertThrows(ForgeRulesRefused.class,
            () -> pullRequests().open(delivery(MAIN, "blocked", REVIEWED))));

      // repository, rights, base head, branch absent, file absent at base, branch
      // created, push refused, then the branch deleted from the base commit
      assertEquals(before + 8, AzureDevOpsSimulation.settledCalls(), "the branch Foundry created is deleted");
      assertEquals(List.of(), logged, "Azure DevOps accepted the deletion");
   }

   @Test
   void leavesABranchMovedByAnotherClientAndSaysSo() {
      List<LogRecord> logged = logged(() -> assertEquals(new BranchName("foundry/order-api-1.3-moved"),
            assertThrows(PullRequestBranchExists.class, () -> pullRequests().open(delivery(MAIN, "moved", REVIEWED)))
                  .branch()));

      assertEquals(1, logged.size(), "the branch left behind is told");
      assertTrue(logged.get(0).getMessage().contains("foundry/order-api-1.3-moved"), logged.get(0).getMessage());
   }

   @Test
   void deletesTheBranchOfAPullRequestAzureDevOpsDoesNotOpen() {
      long before = AzureDevOpsSimulation.settledCalls();

      List<LogRecord> logged = logged(() -> assertEquals(new BranchName("foundry/order-api-1.3-unopened"),
            assertThrows(PullRequestRefused.class, () -> pullRequests().open(delivery(MAIN, "unopened", REVIEWED)))
                  .branch()));

      // repository, rights, base head, branch absent, file absent at base, branch
      // created, push, pull request refused, then the branch deleted from the
      // pushed commit
      assertEquals(before + 9, AzureDevOpsSimulation.settledCalls(), "the branch left behind is deleted");
      assertEquals(List.of(), logged, "Azure DevOps accepted the deletion");
   }

   @Test
   void tellsABranchItCouldNotDeleteWithoutItsToken() {
      List<LogRecord> logged = logged(() -> assertEquals(Forge.AZURE_DEVOPS,
            assertThrows(PullRequestRefused.class, () -> pullRequests().open(delivery(MAIN, "vanished", REVIEWED)))
                  .forge()));

      assertEquals(1, logged.size(), "the failed deletion is told");
      LogRecord record = logged.get(0);
      assertEquals(Level.WARNING, record.getLevel());
      assertTrue(record.getMessage().contains("foundry/order-api-1.3-vanished"), record.getMessage());
      assertTrue(record.getMessage().contains("staleOldObjectId"), record.getMessage());
      assertFalse(record.getMessage().contains(AzureDevOpsSimulation.WRITE_TOKEN), record.getMessage());
   }

   @Test
   void sendsNoPushNorPullRequestTheSimulatedAzureDevOpsDoesNotExpect() {
      PullRequestText otherTitle = new PullRequestText("foundry: other title", "Exemples relus par Karim.");
      PullRequestText otherBody = new PullRequestText("foundry: examples for Order API 1.3", "Autre description.");

      assertThrows(ForgeUnavailable.class, () -> pullRequests().open(delivery(MAIN, "1a2b3c4d", otherTitle)));
      assertThrows(ForgeUnavailable.class, () -> pullRequests().open(delivery(MAIN, "1a2b3c4d", otherBody)));
   }

   // AC-04 — the missing right is named, no branch is left behind
   @Test
   void namesTheMissingRightOfATokenThatMayNeitherEvaluateNorWriteWithoutLeavingABranch() {
      long before = AzureDevOpsSimulation.settledCalls();

      ForgePermissionMissing refusal = assertThrows(ForgePermissionMissing.class,
            () -> access(AzureDevOpsSimulation.READ_TOKEN, "pat").pullRequests()
                  .open(delivery(MAIN, "9e8f7a6b", REVIEWED)));

      assertEquals(CODE_WRITE, refusal.permission());
      // repository, rights not evaluated (401), base head, branch absent, file
      // absent at base, the creation of the branch refused: no push, no
      // pull request, no deletion
      assertEquals(before + 6, AzureDevOpsSimulation.settledCalls(), "the refused creation leaves no branch");
   }

   @Test
   void namesTheMissingRightOfAnExpiredTokenAzureDevOpsAnswersWithItsSignInPage() {
      long before = AzureDevOpsSimulation.settledCalls();
      AzureDevOpsAccess expired = access(AzureDevOpsSimulation.EXPIRED_TOKEN, "pat");

      ForgePermissionMissing refusal = assertThrows(ForgePermissionMissing.class,
            () -> expired.pullRequests().open(delivery(MAIN, "2b3c4d5e", REVIEWED)));

      assertEquals(CODE_WRITE, refusal.permission());
      assertEquals(before + 1, AzureDevOpsSimulation.settledCalls(), "only the repository is asked");
      assertThrows(RepositoryUnavailable.class, () -> expired.contracts()
            .contractAt(ContractLocation.of(Forge.AZURE_DEVOPS, ORDER_API, "main", "openapi.yaml")));
   }

   @Test
   void refusesADescriptionAzureDevOpsDoesNotKeepBeforeAnyCall() {
      long before = AzureDevOpsSimulation.settledCalls();
      PullRequestText long4001 = new PullRequestText("foundry: examples for Order API 1.3", "x".repeat(4001));

      PullRequestBodyTooLong refusal = assertThrows(PullRequestBodyTooLong.class,
            () -> pullRequests().open(delivery(MAIN, "7f3a9c2e", long4001)));

      assertEquals(4000, refusal.limit());
      assertEquals(before, AzureDevOpsSimulation.settledCalls(), "Azure DevOps is not asked");
   }

   @Test
   void sendsADescriptionOfExactlyTheLengthAzureDevOpsKeeps() {
      PullRequestText long4000 = new PullRequestText("foundry: examples for Order API 1.3", "x".repeat(4000));

      // the simulation opens only the reviewed description: past the guard, it
      // refuses this one at the pull request
      assertThrows(ForgeUnavailable.class, () -> pullRequests().open(delivery(MAIN, "4a0b0c0d", long4000)));
   }

   @Test
   void refusesABaseBranchOrARepositoryItCannotReach() {
      RepositoryBranch develop = RepositoryBranch.of(Forge.AZURE_DEVOPS, ORDER_API, "develop");
      RepositoryBranch unknown = RepositoryBranch.of(Forge.AZURE_DEVOPS, "contoso/Payments/unknown-api", "main");

      assertEquals(develop, assertThrows(ForgeRepositoryNotFound.class,
            () -> pullRequests().open(delivery(develop, "7f3a9c2e", REVIEWED))).base());
      assertEquals(unknown, assertThrows(ForgeRepositoryNotFound.class,
            () -> pullRequests().open(delivery(unknown, "7f3a9c2e", REVIEWED))).base());
   }

   @Test
   void anAzureDevOpsThatDoesNotAnswerIsUnavailable() {
      AzureDevOpsAccess silent = AzureDevOpsAccess.of(URI.create("http://localhost:1"), TIMEOUT,
            token(AzureDevOpsSimulation.WRITE_TOKEN, "pat"));

      assertThrows(RepositoryUnavailable.class, () -> silent.contracts()
            .contractAt(ContractLocation.of(Forge.AZURE_DEVOPS, ORDER_API, "main", "openapi.yaml")));
      assertThrows(ForgeUnavailable.class, () -> silent.pullRequests().open(delivery(MAIN, "7f3a9c2e", REVIEWED)));
   }

   @Test
   void anUnknownTokenIsUnavailableToReadNamesTheMissingRightToWriteAndIsNeverShown() {
      AzureDevOpsToken unknown = token("not-a-known-token", "pat");

      RepositoryUnavailable refusal = assertThrows(RepositoryUnavailable.class,
            () -> AzureDevOpsAccess.of(AzureDevOpsSimulation.url(), TIMEOUT, unknown).contracts()
                  .contractAt(ContractLocation.of(Forge.AZURE_DEVOPS, ORDER_API, "main", "openapi.yaml")));

      assertFalse(String.valueOf(refusal.getCause().getMessage()).contains("not-a-known-token"));
      assertFalse(unknown.toString().contains("not-a-known-token"), unknown.toString());
      assertEquals(CODE_WRITE,
            assertThrows(ForgePermissionMissing.class,
                  () -> AzureDevOpsAccess.of(AzureDevOpsSimulation.url(), TIMEOUT, unknown).pullRequests()
                        .open(delivery(MAIN, "7f3a9c2e", REVIEWED)))
                  .permission());
   }

   @Test
   void withoutAnAzureDevOpsTokenNothingIsReachable() {
      AzureDevOpsAccess none = AzureDevOpsAccess.none();

      assertEquals(Forge.AZURE_DEVOPS,
            assertThrows(RepositoryUnavailable.class,
                  () -> none.contracts()
                        .contractAt(ContractLocation.of(Forge.AZURE_DEVOPS, ORDER_API, "main", "openapi.yaml")))
                  .forge());
      assertEquals(Forge.AZURE_DEVOPS,
            assertThrows(ForgeUnavailable.class, () -> none.pullRequests().open(delivery(MAIN, "7f3a9c2e", REVIEWED)))
                  .forge());
   }

   @Test
   void opensThePullRequestPinnedByItsIdAndTheCommitFoundryPushed() {
      assertEquals(Optional.of(new PullRequestPin("42", new MergeCommit(PUSHED))),
            pullRequests().open(delivery(MAIN, "7f3a9c2e", REVIEWED)).pin());
   }

   @Test
   void readsAReadyPullRequestByItsIdThenCompletesItWithTheCommitFoundryPushedWithoutBypassingPolicies() {
      PullRequestMerges merges = merges();
      PullRequestLocation pullRequest = pinned(MAIN, "42", PUSHED);

      assertEquals(new ForgePullRequestStatus("42", PUSHED, MergeReadiness.READY, "succeeded"),
            merges.statusOf(pullRequest));
      assertEquals(new ForgeMergeResult(ForgeMergeOutcome.MERGED, "9f8e7d6c5b4a39281706f5e4d3c2b1a098765432"),
            merges.merge(pullRequest));
   }

   @Test
   void tellsAPullRequestWhosePoliciesRunIsInConflictAbandonedOrCompletedAlready() {
      PullRequestMerges merges = merges();

      assertEquals(MergeReadiness.WAITING, merges.statusOf(pinned(MAIN, "18", PUSHED)).readiness());
      assertEquals(new ForgePullRequestStatus("19", PUSHED, MergeReadiness.BLOCKED, "conflicts"),
            merges.statusOf(pinned(MAIN, "19", PUSHED)));
      assertEquals(new ForgePullRequestStatus("23", PUSHED, MergeReadiness.CLOSED, "abandoned"),
            merges.statusOf(pinned(MAIN, "23", PUSHED)));
      assertEquals(
            new ForgePullRequestStatus("24", PUSHED, MergeReadiness.MERGED, "9f8e7d6c5b4a39281706f5e4d3c2b1a098765432"),
            merges.statusOf(pinned(MAIN, "24", PUSHED)));
   }

   @Test
   void tellsAPullRequestWhoseTargetIsNoLongerTheBranchFoundryOpenedItOnRetargeted() {
      PullRequestMerges merges = merges();

      assertEquals(new ForgePullRequestStatus("26", PUSHED, MergeReadiness.RETARGETED, "release/1.x"),
            merges.statusOf(pinned(MAIN, "26", PUSHED)));
      assertEquals(new ForgePullRequestStatus("42", PUSHED, MergeReadiness.RETARGETED, "main"),
            merges.statusOf(pinned(RepositoryBranch.of(Forge.AZURE_DEVOPS, ORDER_API, "release/1.x"), "42", PUSHED)));
   }

   @Test
   void readsTheCommitPushedOnTheBranchAfterFoundrysAsItsHead() {
      assertEquals("c3d4e5f6a7b8c9d0e1f2a3b4c5d6e7f8a9b0c1d2", merges().statusOf(pinned(MAIN, "22", PUSHED)).head());
   }

   @Test
   void aCompletionAzureDevOpsRefusesOrWhoseSourceMovedIsNotMerged() {
      PullRequestMerges merges = merges();

      assertEquals(
            new ForgeMergeResult(ForgeMergeOutcome.REFUSED,
                  "TF401027: You need the Git PullRequestBypassPolicy permission to perform this action."),
            merges.merge(pinned(MAIN, "20", PUSHED)));
      assertEquals(ForgeMergeOutcome.MOVED, merges.merge(pinned(MAIN, "21", PUSHED)).outcome());
   }

   @Test
   void aCompletionAzureDevOpsLeavesActiveIsPendingNotMerged() {
      assertEquals(new ForgeMergeResult(ForgeMergeOutcome.PENDING, "active"),
            merges().merge(pinned(MAIN, "25", PUSHED)));
   }

   @Test
   void aCompletionOfAnotherHeadThanTheCommitFoundryPushedIsNeverAccepted() {
      assertEquals(ForgeMergeOutcome.REFUSED,
            merges().merge(pinned(MAIN, "42", "0000000000000000000000000000000000000000")).outcome());
   }

   @Test
   void readsNoPullRequestWithATokenThatMayNotReadThemNorOfARepositoryItCannotReach() {
      RepositoryBranch unknown = RepositoryBranch.of(Forge.AZURE_DEVOPS, "contoso/Payments/unknown-api", "main");

      assertEquals(CODE_WRITE,
            assertThrows(ForgePermissionMissing.class,
                  () -> access(AzureDevOpsSimulation.READ_TOKEN, "pat").merges().statusOf(pinned(MAIN, "42", PUSHED)))
                  .permission());
      assertThrows(ForgeRepositoryNotFound.class, () -> merges().statusOf(pinned(unknown, "42", PUSHED)));
      assertThrows(ForgeUnavailable.class,
            () -> AzureDevOpsAccess.none().merges().statusOf(pinned(MAIN, "42", PUSHED)));
   }

   /** What the pull request gateway logs while this runs. */
   private static List<LogRecord> logged(Runnable run) {
      Logger logger = Logger.getLogger("io.github.qa.foundry.infrastructure.azuredevops.AzureDevOpsPullRequests");
      List<LogRecord> records = new ArrayList<>();
      Handler handler = new Handler() {
         @Override
         public void publish(LogRecord record) {
            records.add(record);
         }

         @Override
         public void flush() {
            // Kept in memory.
         }

         @Override
         public void close() {
            // Nothing held.
         }
      };
      logger.addHandler(handler);
      try {
         run.run();
      } finally {
         logger.removeHandler(handler);
      }
      return records;
   }

   private static RepositoryContracts contracts() {
      return access(AzureDevOpsSimulation.WRITE_TOKEN, "pat").contracts();
   }

   private static PullRequestForge pullRequests() {
      return access(AzureDevOpsSimulation.WRITE_TOKEN, "pat").pullRequests();
   }

   private static PullRequestMerges merges() {
      return access(AzureDevOpsSimulation.WRITE_TOKEN, "pat").merges();
   }

   private static PullRequestLocation pinned(RepositoryBranch base, String number, String head) {
      return new PullRequestLocation(new PullRequestBranches(base, new BranchName("foundry/order-api-1.3-7f3a9c2e")),
            URI.create("https://dev.azure.com/contoso/Payments/_git/order-api/pullrequest/" + number),
            new PullRequestPin(number, new MergeCommit(head)));
   }

   private static AzureDevOpsAccess access(String token, String kind) {
      return AzureDevOpsAccess.of(AzureDevOpsSimulation.url(), TIMEOUT, token(token, kind));
   }

   private static AzureDevOpsToken token(String token, String kind) {
      return AzureDevOpsToken.fromFile(AzureDevOpsSimulation.tokenFile(token), kind);
   }

   private static PullRequestDelivery delivery(RepositoryBranch base, String proposal, PullRequestText text) {
      return delivery(base, proposal, text, List.of(EXAMPLES_FILE));
   }

   private static PullRequestDelivery delivery(RepositoryBranch base, String proposal, PullRequestText text,
         List<ProposedFile> files) {
      ProposedContent content = new ProposedContent(
            new ProposalSubject(ApiIdentity.of("Order API", "1.3"), new FileStem("order-api-1.3")),
            new ProposedFiles(files), new CoverageReport(List.of()));
      return PullRequestDelivery.of(base, new ProposalId(proposal),
            new ApprovedSnapshot(new DeliveryContent(content, text)));
   }
}
