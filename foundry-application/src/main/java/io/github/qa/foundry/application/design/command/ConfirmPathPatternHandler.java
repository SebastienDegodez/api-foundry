package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.PathDecisionClock;
import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.design.query.ListPathPatternsHandler;
import io.github.qa.foundry.application.design.query.ObservedPathPattern;
import io.github.qa.foundry.application.design.query.PathPatternList;
import io.github.qa.foundry.domain.design.PathConfirmation;
import io.github.qa.foundry.domain.design.PatternStatus;

/**
 * Handles {@link ConfirmPathPattern}: the pattern, one of the team space's now,
 * confirmed and journaled with its decider and time (E2.12); refused with
 * {@link PathPatternNotFound} otherwise, nothing journaled. A pattern already
 * confirmed or corrected is answered as it is, nothing journaled.
 */
public final class ConfirmPathPatternHandler {
   private final PathDecisionRecorder recorder;

   public ConfirmPathPatternHandler(ListPathPatternsHandler patterns, PathDecisionJournal journal,
         PathDecisionClock clock) {
      this.recorder = new PathDecisionRecorder(patterns, journal, clock);
   }

   public PathPatternList handle(ConfirmPathPattern command) {
      PathPatternList now = recorder.now(command.teamSpaceId());
      ObservedPathPattern listed = PathDecisionRecorder.listed(now, command.pattern());
      if (listed.status() != PatternStatus.PROPOSED) {
         return now;
      }
      return recorder.record(command.teamSpaceId(), now, new PathConfirmation(listed.pattern()), command.decider());
   }
}
