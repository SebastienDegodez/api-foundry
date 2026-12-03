package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.PathDecisionClock;
import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.design.query.ListPathPatternsHandler;
import io.github.qa.foundry.application.design.query.PathPatternList;
import io.github.qa.foundry.domain.design.PathConfirmation;

/**
 * Handles {@link ConfirmPathPattern}: the pattern, one of the team space's now,
 * confirmed and journaled with its decider and time (E2.12); refused with
 * {@link PathPatternNotFound} otherwise, nothing journaled.
 */
public final class ConfirmPathPatternHandler {
   private final PathDecisionRecorder recorder;

   public ConfirmPathPatternHandler(ListPathPatternsHandler patterns, PathDecisionJournal journal,
         PathDecisionClock clock) {
      this.recorder = new PathDecisionRecorder(patterns, journal, clock);
   }

   public PathPatternList handle(ConfirmPathPattern command) {
      return recorder.record(command.teamSpaceId(),
            new PathConfirmation(recorder.listed(command.teamSpaceId(), command.pattern())), command.decider());
   }
}
