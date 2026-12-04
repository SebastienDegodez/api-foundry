package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.PathDecisionClock;
import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.design.query.ListPathPatterns;
import io.github.qa.foundry.application.design.query.ListPathPatternsHandler;
import io.github.qa.foundry.application.design.query.ObservedPathPattern;
import io.github.qa.foundry.application.design.query.PathPatternList;
import io.github.qa.foundry.domain.design.Decider;
import io.github.qa.foundry.domain.design.PathDecision;
import io.github.qa.foundry.domain.design.PathDecisionStamp;
import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * What both path decisions do (E2.12): find the pattern among the team space's
 * patterns now ({@link PathPatternNotFound} otherwise), journal the decision
 * with its decider and time, at most {@value #LIMIT} per team space
 * ({@link PathDecisionsFull} after), and answer the patterns once it applies.
 */
final class PathDecisionRecorder {
   /** The path decisions a team space keeps at most. */
   static final int LIMIT = 10_000;

   private final ListPathPatternsHandler patterns;
   private final PathDecisionJournal journal;
   private final PathDecisionClock clock;

   PathDecisionRecorder(ListPathPatternsHandler patterns, PathDecisionJournal journal, PathDecisionClock clock) {
      this.patterns = patterns;
      this.journal = journal;
      this.clock = clock;
   }

   PathPatternList now(TeamSpaceId teamSpaceId) {
      return patterns.handle(new ListPathPatterns(teamSpaceId));
   }

   static ObservedPathPattern listed(PathPatternList now, String pattern) {
      return now.find(pattern).orElseThrow(() -> new PathPatternNotFound(pattern));
   }

   PathPatternList record(TeamSpaceId teamSpaceId, PathPatternList now, PathDecision decision, Decider decider) {
      if (now.decisions().size() >= LIMIT) {
         throw new PathDecisionsFull(LIMIT);
      }
      journal.record(teamSpaceId, new PathPatternDecided(decision, new PathDecisionStamp(decider, clock.now())));
      return now(teamSpaceId);
   }
}
