package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * The notes the producer of a proposal reports about it as a whole, in the
 * order it reported them (story #55).
 */
final class ProposalNotes {
   private final List<ProposalNote> notes;

   ProposalNotes(List<ProposalNote> notes) {
      this.notes = List.copyOf(notes);
   }

   boolean holdsAny() {
      return !notes.isEmpty();
   }

   void describeTo(ProposalDescription description) {
      description.notes(notes);
   }

   void recordTo(ProposalRecording recording) {
      recording.notes(notes);
   }
}
