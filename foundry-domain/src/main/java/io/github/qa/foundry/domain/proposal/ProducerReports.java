package io.github.qa.foundry.domain.proposal;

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

   void describeNotesTo(ProposalDescription description) {
      notes.describeTo(description);
   }

   void describeNoticesTo(ProposalDescription description) {
      notices.describeTo(description);
   }
}
