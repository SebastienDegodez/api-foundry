package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.PathDecisionClock;
import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.design.query.ListPathPatternsHandler;
import io.github.qa.foundry.application.design.query.PathPatternList;
import io.github.qa.foundry.domain.design.NamingOrigin;
import io.github.qa.foundry.domain.design.PathCorrection;
import io.github.qa.foundry.domain.design.PathPattern;

/**
 * Handles {@link CorrectPathPattern}: the pattern, one of the team space's now
 * ({@link PathPatternNotFound} otherwise), corrected into a valid pattern
 * ({@code PathPatternInvalid}) of the same shape and with no generic name
 * ({@code PathCorrectionInvalid}), journaled with its decider and time; it
 * applies to every call that follows (E2.12). A refused correction journals
 * nothing; nor does a correction of a pattern into itself, answered as it is.
 */
public final class CorrectPathPatternHandler {
   private final PathDecisionRecorder recorder;

   public CorrectPathPatternHandler(ListPathPatternsHandler patterns, PathDecisionJournal journal,
         PathDecisionClock clock) {
      this.recorder = new PathDecisionRecorder(patterns, journal, clock);
   }

   public PathPatternList handle(CorrectPathPattern command) {
      PathPatternList now = recorder.now(command.teamSpaceId());
      PathPattern proposed = PathDecisionRecorder.listed(now, command.proposed()).pattern();
      PathCorrection correction = new PathCorrection(proposed,
            PathPattern.parse(command.corrected(), NamingOrigin.person()));
      if (correction.corrected().text().equals(proposed.text())) {
         return now;
      }
      return recorder.record(command.teamSpaceId(), now, correction, command.decider());
   }
}
