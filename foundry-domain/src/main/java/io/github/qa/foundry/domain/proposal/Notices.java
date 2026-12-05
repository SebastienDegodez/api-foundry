package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * The notices the producer of a proposal reports about single operations, in
 * the order it reported them (E1.2).
 */
final class Notices {
   private final List<Notice> notices;

   Notices(List<Notice> notices) {
      this.notices = List.copyOf(notices);
   }

   void describeTo(ProposalDescription description) {
      notices.forEach(description::notice);
   }

   void recordTo(ProposalRecording recording) {
      recording.notices(notices);
   }
}
