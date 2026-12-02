package io.github.qa.foundry.application.proposal;

import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;

import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.feature.decisionjournal.LineRejectionFilter;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.proposal.api.CheckDelivery;
import io.github.qa.foundry.application.proposal.api.CheckDeliveryHandler;
import io.github.qa.foundry.application.proposal.api.CheckVerdict;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.ApproveProposal;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescription;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.command.RejectItem;
import io.github.qa.foundry.application.proposal.command.RejectItemHandler;
import io.github.qa.foundry.domain.proposal.CheckReport;
import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.PullRequestDescriptionFrozen;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.CountDownLatch;
import java.util.concurrent.TimeUnit;
import org.junit.jupiter.api.Test;

/**
 * What leaves Foundry is exactly what the checks of E1.10 read (P-I5): a
 * decision or an edit made while an approval runs cannot slip unchecked content
 * or text into the approved snapshot, the text a person never edited is frozen
 * too, and the checks read the pull request text as well as the files.
 */
class DeliveryIntegrityTest {
   private static final ProposalId PROPOSAL = new ProposalId("proposal-integrity");
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final String TOKEN = "ghp_" + "a".repeat(36);
   private static final ReviewItemKey NOMINAL = key("nominal");
   private static final ReviewItemKey LEAKING = key(TOKEN);
   private static final Reviewer CLAIRE = new Reviewer("Claire");

   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final LineRejectionFilter rejectionFilter = new LineRejectionFilter();
   private final AcceptItemHandler acceptItem = new AcceptItemHandler(proposals, proposals::save,
         new InMemoryDecisionJournal(), new FixedDecisionClock());
   private final RejectItemHandler rejectItem = new RejectItemHandler(proposals, proposals::save,
         new InMemoryDecisionJournal(), new FixedDecisionClock());
   private final EditPullRequestDescriptionHandler editDescription = new EditPullRequestDescriptionHandler(proposals,
         proposals::save);

   @Test
   void aDecisionMadeWhileTheChecksRunDoesNotSlipUncheckedContentIntoTheSnapshot() {
      submit();
      acceptItem.handle(new AcceptItem(PROPOSAL, PAYMENTS, NOMINAL, CLAIRE));
      rejectItem.handle(new RejectItem(PROPOSAL, PAYMENTS, LEAKING, CLAIRE, new DecisionReason("jeton")));
      ScriptedDeliveryChecks checks = new ScriptedDeliveryChecks();
      // Another request accepts the rejected item while the checks read the
      // candidate.
      ApproveProposalHandler approve = new ApproveProposalHandler(proposals, proposals::save,
            DeliveryGates.gate(rejectionFilter, candidate -> {
               CheckReport report = checks.check(candidate);
               acceptItem.handle(new AcceptItem(PROPOSAL, PAYMENTS, LEAKING, CLAIRE));
               return report;
            }));

      approve.handle(new ApproveProposal(PROPOSAL, PAYMENTS));

      assertFalse(snapshotText().contains(TOKEN), snapshotText());
   }

   @Test
   void anEditMadeWhileTheApprovalRunsIsInTheSnapshotOrRefused() throws Exception {
      submit();
      acceptItem.handle(new AcceptItem(PROPOSAL, PAYMENTS, NOMINAL, CLAIRE));
      rejectItem.handle(new RejectItem(PROPOSAL, PAYMENTS, LEAKING, CLAIRE, new DecisionReason("jeton")));
      CountDownLatch checking = new CountDownLatch(1);
      CountDownLatch edited = new CountDownLatch(1);
      ScriptedDeliveryChecks checks = new ScriptedDeliveryChecks();
      ApproveProposalHandler approve = new ApproveProposalHandler(proposals, proposals::save,
            DeliveryGates.gate(rejectionFilter, candidate -> {
               checking.countDown();
               await(edited);
               return checks.check(candidate);
            }));

      CompletableFuture<Void> approval = CompletableFuture
            .runAsync(() -> approve.handle(new ApproveProposal(PROPOSAL, PAYMENTS)));
      await(checking);
      CompletableFuture<Boolean> edit = CompletableFuture.supplyAsync(() -> {
         try {
            editDescription.handle(new EditPullRequestDescription(PROPOSAL, PAYMENTS, "Relu par Claire", "corps"));
            return true;
         } catch (PullRequestDescriptionFrozen frozen) {
            return false;
         }
      });
      // The edit either waits for the approval or lands first; give it the chance to
      // land.
      Thread.sleep(200);
      edited.countDown();
      approval.get(5, TimeUnit.SECONDS);

      boolean answeredOk = edit.get(5, TimeUnit.SECONDS);
      String frozenTitle = proposals.find(PROPOSAL, PAYMENTS).orElseThrow().approvedSnapshot().description().title()
            .value();
      assertEquals(answeredOk, "Relu par Claire".equals(frozenTitle),
            "edit answered " + answeredOk + ", frozen title " + frozenTitle);
   }

   @Test
   void theGeneratedDescriptionIsFrozenAtApprovalWhenNobodyEditedIt() {
      submit();
      acceptItem.handle(new AcceptItem(PROPOSAL, PAYMENTS, NOMINAL, CLAIRE));
      rejectItem.handle(new RejectItem(PROPOSAL, PAYMENTS, LEAKING, CLAIRE, new DecisionReason("jeton")));

      new ApproveProposalHandler(proposals, proposals::save,
            DeliveryGates.gate(rejectionFilter, new ScriptedDeliveryChecks()))
            .handle(new ApproveProposal(PROPOSAL, PAYMENTS));

      assertEquals(new PullRequestText("Examples for API Pastry 2.0", ""), new PullRequestText(
            proposals.find(PROPOSAL, PAYMENTS).orElseThrow().approvedSnapshot().description().title().value(), ""));
   }

   @Test
   void theChecksReadThePullRequestTextToo() {
      submit();
      editDescription.handle(new EditPullRequestDescription(PROPOSAL, PAYMENTS, "Examples", "token " + TOKEN));
      rejectItem.handle(new RejectItem(PROPOSAL, PAYMENTS, LEAKING, CLAIRE, new DecisionReason("jeton")));

      List<CheckVerdict> failed = new CheckDeliveryHandler(proposals,
            DeliveryGates.gate(rejectionFilter, new ScriptedDeliveryChecks()))
            .handle(new CheckDelivery(PROPOSAL.value(), PAYMENTS)).checks().stream()
            .filter(check -> check.outcome().equals("failed")).toList();

      assertEquals(List.of("no-secret"), failed.stream().map(CheckVerdict::check).toList());
   }

   private void submit() {
      new SubmitProposalHandler(proposals::save)
            .handle(new SubmitProposal(PROPOSAL.value(), PAYMENTS, "API Pastry", "2.0", "api-pastry-2.0",
                  List.of(new SubmittedFile("examples/api-pastry-2.0.examples.yaml",
                        LineRejectionFilter.line(NOMINAL) + "\n" + LineRejectionFilter.line(LEAKING))),
                  List.of(draft(NOMINAL), draft(LEAKING))));
   }

   private String snapshotText() {
      return proposals.find(PROPOSAL, PAYMENTS).orElseThrow().approvedSnapshot().files().stream()
            .map(file -> file.content()).reduce("", String::concat);
   }

   private static ReviewItemDraft draft(ReviewItemKey key) {
      return new ReviewItemDraft(key.operation(), key.itemName().value(), "nominal");
   }

   private static ReviewItemKey key(String itemName) {
      return new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName(itemName));
   }

   private static void await(CountDownLatch latch) {
      try {
         latch.await(5, TimeUnit.SECONDS);
      } catch (InterruptedException interrupted) {
         Thread.currentThread().interrupt();
      }
   }

}
