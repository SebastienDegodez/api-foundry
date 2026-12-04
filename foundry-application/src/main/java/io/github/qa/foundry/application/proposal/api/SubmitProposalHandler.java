package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.application.proposal.command.AcceptAutomatically;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import java.util.function.Consumer;
import io.github.qa.foundry.domain.proposal.CoverageGap;
import io.github.qa.foundry.domain.proposal.ProposedDelivery;
import io.github.qa.foundry.domain.proposal.Severity;
import io.github.qa.foundry.domain.proposal.SourceContract;
import io.github.qa.foundry.domain.proposal.CoverageReport;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ItemNote;
import io.github.qa.foundry.domain.proposal.ItemValues;
import io.github.qa.foundry.domain.proposal.Notice;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalNote;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.Provenance;
import io.github.qa.foundry.domain.proposal.ReviewItem;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.RepresentedCalls;
import io.github.qa.foundry.domain.proposal.ScenarioProvenance;
import io.github.qa.foundry.domain.proposal.TraceSource;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * Handles {@link SubmitProposal}: maps the published records to a new
 * {@link Proposal} whose items all await a decision, with the coverage report
 * of what the submission could not cover, and commits it; then, when it is
 * given the team's rule, lets that rule accept what it accepts (E4.3).
 */
public final class SubmitProposalHandler {
   private static final System.Logger LOGGER = System.getLogger(SubmitProposalHandler.class.getName());
   private final UnitOfWork unitOfWork;
   private final Consumer<AcceptAutomatically> teamRule;

   /** A submission no rule follows: every item awaits a person. */
   public SubmitProposalHandler(UnitOfWork unitOfWork) {
      this(unitOfWork, accepted -> {
      });
   }

   /**
    * A submission followed by the team's explicit rule of automatic acceptance
    * (E4.3), once the proposal is committed.
    */
   public SubmitProposalHandler(UnitOfWork unitOfWork, Consumer<AcceptAutomatically> teamRule) {
      this.unitOfWork = unitOfWork;
      this.teamRule = teamRule;
   }

   public void handle(SubmitProposal command) {
      ProposedContent content = new ProposedContent(
            new ProposalSubject(ApiIdentity.of(command.apiName(), command.apiVersion()),
                  new FileStem(command.fileStem())),
            new ProposedFiles(
                  command.files().stream().map(file -> new ProposedFile(file.path(), file.content())).toList()),
            new CoverageReport(command.uncovered().stream().map(SubmitProposalHandler::gap).toList()));
      unitOfWork.commit(Proposal.submit(new ProposalId(command.proposalId()), command.teamSpaceId(),
            new ProposedDelivery(content,
                  command.contract().map(contract -> new SourceContract(contract.path(), contract.content()))),
            command.items().stream().map(SubmitProposalHandler::pending).toList(),
            command.notices().stream().map(notice -> new Notice(notice.operation(), notice.reason())).toList(),
            command.notes().stream().map(note -> new ProposalNote(note.reason(), note.parameters())).toList()));
      acceptAutomatically(new AcceptAutomatically(new ProposalId(command.proposalId()), command.teamSpaceId()));
   }

   /**
    * The team's rule never fails a committed submission: whatever it could not do
    * leaves the items it did not accept pending, for a person (E4.3).
    */
   private void acceptAutomatically(AcceptAutomatically command) {
      try {
         teamRule.accept(command);
      } catch (RuntimeException failure) {
         LOGGER.log(System.Logger.Level.WARNING,
               "The team rule could not accept proposal " + command.proposalId().value() + "; its items await a person",
               failure);
      }
   }

   private static ReviewItem pending(ReviewItemDraft draft) {
      return ReviewItem
            .pending(
                  new ReviewItemKey(draft
                        .operation(), new ItemName(draft.itemName())),
                  new Provenance(draft.technique(), draft.algorithm(),
                        new ItemValues(draft.values().stream()
                              .map(value -> new ValueProvenance(value.path(), value.value(), value.origin())).toList(),
                              draft.notes().stream().map(note -> new ItemNote(note.path(), note.reason())).toList()),
                        new TraceSource(
                              draft.scenario()
                                    .map(scenario -> new ScenarioProvenance(scenario.reference(), scenario.link())),
                              draft.observedCalls().map(RepresentedCalls::new))),
                  draft.severity().map(Severity::named).orElse(Severity.COMPATIBLE));
   }

   private static CoverageGap gap(CoverageGapDraft draft) {
      return new CoverageGap(draft.operation(), draft.field(), new Provenance(draft.technique(), draft.algorithm()),
            draft.reason());
   }
}
