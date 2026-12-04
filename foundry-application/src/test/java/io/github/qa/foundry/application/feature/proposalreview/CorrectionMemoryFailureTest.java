package io.github.qa.foundry.application.feature.proposalreview;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.api.ValueDraft;
import io.github.qa.foundry.application.proposal.command.CorrectItem;
import io.github.qa.foundry.application.proposal.command.CorrectItemHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RememberCorrectionHandler;
import io.github.qa.foundry.application.teamcontext.port.MemoryJournal;
import io.github.qa.foundry.domain.proposal.Correction;
import io.github.qa.foundry.domain.proposal.ExampleEditing;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.MemoryEntry;
import io.github.qa.foundry.domain.teamcontext.TeamMemory;
import java.io.UncheckedIOException;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * A correction is committed and journaled before the team memory learns it
 * (E4.2): a memory journal that cannot be written never refuses the correction.
 */
class CorrectionMemoryFailureTest {
   private static final ProposalId PASTRY = new ProposalId("api-pastry-2.0-editor");
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final ReviewItemKey PRICE = new ReviewItemKey(new OperationKey("PATCH /pastries/{name}"),
         new ItemName("Price at minimum"));

   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final InMemoryDecisionJournal journal = new InMemoryDecisionJournal();
   private final LineExamples examples = new LineExamples();
   private final MemoryJournal broken = new MemoryJournal() {
      @Override
      public void record(TeamSpaceId teamSpaceId, MemoryEntry entry, String author) {
         throw new UncheckedIOException("disk full", new java.io.IOException("disk full"));
      }

      @Override
      public TeamMemory memory(TeamSpaceId teamSpaceId) {
         return new TeamMemory(List.of());
      }
   };

   @Test
   void aMemoryThatCannotLearnLeavesTheCorrectionSaved() {
      List<ValueDraft> values = List.of(new ValueDraft("request.body.price", "0.01", "technique"));
      new SubmitProposalHandler(proposals::save)
            .handle(new SubmitProposal(PASTRY.value(), PAYMENTS, "API Pastry", "2.0", PASTRY.value(),
                  List.of(new SubmittedFile("examples/" + PASTRY.value() + ".examples.yaml",
                        LineExamples.line(PRICE, "request.body.price", "0.01"))),
                  List.of(new ReviewItemDraft(PRICE.operation(), PRICE.itemName().value(), "boundary-values",
                        Optional.empty(), values, List.of()))));
      CorrectItemHandler correctItem = new CorrectItemHandler(proposals, proposals::save, journal,
            new FixedDecisionClock(), new ExampleEditing(new ContractRules(), examples),
            new RememberCorrectionHandler(broken));

      correctItem.handle(new CorrectItem(PASTRY, PAYMENTS, PRICE, new Reviewer("Claire"),
            new Correction("request.body.price", "0.10")));

      assertTrue(new RetrieveProposalHandler(proposals).handle(new RetrieveProposal(PASTRY, PAYMENTS)).items()
            .getFirst().values().contains(new ValueProvenance("request.body.price", "0.10", "reviewer")));
      assertEquals(1, journal.decisions(PAYMENTS).size());
   }
}
