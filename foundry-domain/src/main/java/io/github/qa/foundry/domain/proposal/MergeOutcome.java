package io.github.qa.foundry.domain.proposal;

import java.util.Optional;

/**
 * What an automatic merge came to, beyond its state (E4.3): why it stopped, and
 * the words of the forge or the merge commit; nothing while awaiting.
 */
public record MergeOutcome(Optional<MergeStopCause> cause, String words) {
   static final MergeOutcome NONE = new MergeOutcome(Optional.empty(), "");

   public MergeOutcome {
      words = words == null ? "" : words;
   }
}
