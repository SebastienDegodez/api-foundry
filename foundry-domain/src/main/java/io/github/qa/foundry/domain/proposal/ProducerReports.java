package io.github.qa.foundry.domain.proposal;

import java.util.Optional;

/**
 * What the producer of a proposal reports besides its items: its notes about
 * the proposal as a whole (story #55) and its notices about single operations
 * (E1.2). Neither awaits a decision nor is delivered.
 */
final class ProducerReports {
   private final ProposalNotes notes;
   private final Notices notices;

   ProducerReports(ProposalNotes notes, Notices notices) {
      this.notes = notes;
      this.notices = notices;
   }

   /**
    * A note on the proposal as a whole keeps it from an automatic merge: it is for
    * a person (E4.3). Notices on single operations do not.
    */
   Optional<MergeStopCause> automaticMergeHold() {
      return Optional.of(MergeStopCause.PRODUCER_REPORTS).filter(cause -> notes.holdsAny());
   }

   void describeNotesTo(ProposalDescription description) {
      notes.describeTo(description);
   }

   void describeNoticesTo(ProposalDescription description) {
      notices.describeTo(description);
   }

   void recordTo(ProposalRecording recording) {
      notes.recordTo(recording);
      notices.recordTo(recording);
   }
}
