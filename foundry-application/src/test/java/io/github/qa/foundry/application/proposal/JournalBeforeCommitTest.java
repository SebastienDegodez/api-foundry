package io.github.qa.foundry.application.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.RejectItem;
import io.github.qa.foundry.application.proposal.command.RejectItemHandler;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.CoverageReport;
import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.Provenance;
import io.github.qa.foundry.domain.proposal.ReviewItem;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * A decision is appended to the journal before its proposal is committed (PRD
 * §11 Audit): a decision the journal could not keep is never committed.
 */
class JournalBeforeCommitTest {
   private static final ProposalId PROPOSAL = new ProposalId("proposal-1");
   private static final TeamSpaceId TEAM_SPACE = new TeamSpaceId("payments-team");
   private static final ReviewItemKey LIST_PASTRIES = new ReviewItemKey(new OperationKey("GET /pastry"),
         new ItemName("nominal"));

   /** A decision taken through its use case. */
   @FunctionalInterface
   interface UseCaseDecision {
      void take(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal);
   }

   static Stream<Arguments> decisions() {
      UseCaseDecision accept = (proposals, unitOfWork,
            journal) -> new AcceptItemHandler(proposals, unitOfWork, journal, new FixedDecisionClock())
                  .handle(new AcceptItem(PROPOSAL, TEAM_SPACE, LIST_PASTRIES, new Reviewer("Claire")));
      UseCaseDecision reject = (proposals, unitOfWork,
            journal) -> new RejectItemHandler(proposals, unitOfWork, journal, new FixedDecisionClock())
                  .handle(new RejectItem(PROPOSAL, TEAM_SPACE, LIST_PASTRIES, new Reviewer("Karim"),
                        new DecisionReason("doublon")));
      return Stream.of(Arguments.of("AcceptItem", accept), Arguments.of("RejectItem", reject));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("decisions")
   void appendsToTheJournalThenCommits(String useCase, UseCaseDecision decision) {
      List<String> steps = new ArrayList<>();

      decision.take(proposals(), proposal -> steps.add("commit"), journal(() -> steps.add("journal")));

      assertEquals(List.of("journal", "commit"), steps);
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("decisions")
   void commitsNothingTheJournalCouldNotKeep(String useCase, UseCaseDecision decision) {
      List<Proposal> committed = new ArrayList<>();
      DecisionJournal failing = journal(() -> {
         throw new IllegalStateException("disk full");
      });

      assertThrows(IllegalStateException.class, () -> decision.take(proposals(), committed::add, failing));
      assertEquals(List.of(), committed);
   }

   private static ProposalRepository proposals() {
      Proposal proposal = Proposal.submit(PROPOSAL, TEAM_SPACE,
            new ProposedContent(
                  new ProposalSubject(ApiIdentity.of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
                  new ProposedFiles(List.of()), new CoverageReport(List.of())),
            List.of(ReviewItem.pending(LIST_PASTRIES, new Provenance("nominal"))));
      return new ProposalRepository() {
         @Override
         public java.util.List<Proposal> allIn(TeamSpaceId teamSpaceId) {
            return java.util.List.of();
         }

         @Override
         public Optional<Proposal> find(ProposalId id, TeamSpaceId teamSpaceId) {
            return Optional.of(proposal);
         }

         @Override
         public void save(Proposal decided) {
            throw new AssertionError("a handler persists through the unit of work");
         }
      };
   }

   private static DecisionJournal journal(Runnable onRecord) {
      return new DecisionJournal() {
         @Override
         public void record(TeamSpaceId teamSpaceId, ProposalItemDecided decided) {
            onRecord.run();
         }

         @Override
         public List<ProposalItemDecided> decisions(TeamSpaceId teamSpaceId) {
            return List.of();
         }
      };
   }
}
