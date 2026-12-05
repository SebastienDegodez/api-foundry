package io.github.qa.foundry.domain.proposal;

import java.util.Optional;

/**
 * The state of an automatic merge and what it came to (E4.3): awaiting,
 * merging, merged with its merge commit, or stopped with its cause and the
 * forge's words.
 */
public record MergeStatus(MergeState state, MergeOutcome outcome) {
   static final MergeStatus AWAITING = new MergeStatus(MergeState.AWAITING, MergeOutcome.NONE);
   static final MergeStatus MERGING = new MergeStatus(MergeState.MERGING, MergeOutcome.NONE);

   static MergeStatus merged(MergeCommit commit) {
      return new MergeStatus(MergeState.MERGED, new MergeOutcome(Optional.empty(), commit.value()));
   }

   static MergeStatus stopped(MergeStopCause cause, String words) {
      return new MergeStatus(MergeState.STOPPED, new MergeOutcome(Optional.of(cause), words));
   }
}
