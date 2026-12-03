package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.PathDecisionClock;
import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.design.query.ListPathPatterns;
import io.github.qa.foundry.application.design.query.ListPathPatternsHandler;
import io.github.qa.foundry.application.design.query.PathPatternList;
import io.github.qa.foundry.domain.design.Decider;
import io.github.qa.foundry.domain.design.PathDecision;
import io.github.qa.foundry.domain.design.PathDecisionStamp;
import io.github.qa.foundry.domain.design.PathPattern;
import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * What both path decisions do (E2.12): find the pattern among the team space's
 * patterns now ({@link PathPatternNotFound} otherwise), journal the decision
 * with its decider and time, and answer the patterns once it applies.
 */
final class PathDecisionRecorder {
   private final ListPathPatternsHandler patterns;
   private final PathDecisionJournal journal;
   private final PathDecisionClock clock;

   PathDecisionRecorder(ListPathPatternsHandler patterns, PathDecisionJournal journal, PathDecisionClock clock) {
      this.patterns = patterns;
      this.journal = journal;
      this.clock = clock;
   }

   PathPattern listed(TeamSpaceId teamSpaceId, String pattern) {
      return patterns.handle(new ListPathPatterns(teamSpaceId)).find(pattern)
            .orElseThrow(() -> new PathPatternNotFound(pattern));
   }

   PathPatternList record(TeamSpaceId teamSpaceId, PathDecision decision, Decider decider) {
      journal.record(teamSpaceId, new PathPatternDecided(decision, new PathDecisionStamp(decider, clock.now())));
      return patterns.handle(new ListPathPatterns(teamSpaceId));
   }
}
