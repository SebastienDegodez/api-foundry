package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.DivergenceDecisionClock;
import io.github.qa.foundry.application.design.port.DivergenceDecisionJournal;
import io.github.qa.foundry.application.design.port.TeamDivergenceSettings;
import io.github.qa.foundry.application.design.query.DivergenceNotFound;
import io.github.qa.foundry.application.design.query.DivergenceReference;
import io.github.qa.foundry.application.design.query.FollowUpView;
import io.github.qa.foundry.application.design.query.FollowedDivergences;
import io.github.qa.foundry.application.design.query.FollowedDivergences.FollowedDivergence;
import io.github.qa.foundry.application.design.query.ListFieldDivergencesHandler;
import io.github.qa.foundry.domain.design.DivergenceChoice;
import io.github.qa.foundry.domain.design.DivergenceDecided;
import io.github.qa.foundry.domain.design.DivergenceDecisions;
import io.github.qa.foundry.domain.design.DivergenceStamp;
import io.github.qa.foundry.domain.design.DivergenceVerdict;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Handles {@link DecideDivergence} (E2.10, E2.6, principle 1): the choice must
 * be one of the three ({@link DivergenceChoiceUnknown} otherwise) and the
 * divergence one the team space sees now, its own or a common API's
 * ({@link DivergenceNotFound} otherwise, §11 Isolation: another team's
 * divergence answers the same as one that no longer shows). A choice that
 * repeats the one standing changes nothing and is not journaled; once the
 * journal holds {@link FollowedDivergences#LIMIT} decisions, the next one is
 * refused with {@link DivergenceDecisionsFull}; both are checked on the journal
 * as it holds when the decision is appended, in one step. Otherwise the
 * decision is journaled with its decider and its time, and the follow-up of the
 * divergence is answered as it now stands.
 */
public final class DecideDivergenceHandler {
   private final FollowedDivergences followed;
   private final DivergenceDecisionJournal journal;
   private final DivergenceDecisionClock clock;

   public DecideDivergenceHandler(ListFieldDivergencesHandler divergences, TeamDivergenceSettings settings,
         DivergenceDecisionJournal journal, DivergenceDecisionClock clock) {
      this.followed = new FollowedDivergences(divergences, settings, journal);
      this.journal = journal;
      this.clock = clock;
   }

   public FollowUpView handle(DecideDivergence command) {
      DivergenceChoice choice = DivergenceChoice.named(command.choice()).orElseThrow(DivergenceChoiceUnknown::new);
      TeamSpaceId teamSpaceId = command.teamSpaceId();
      FollowedDivergences.Followed team = followed.of(teamSpaceId);
      FollowedDivergence divergence = seen(team, command.divergence());
      DivergenceVerdict verdict = new DivergenceVerdict(divergence.subject(), choice);
      journal.record(teamSpaceId, new DivergenceDecided(verdict, new DivergenceStamp(command.decider(), clock.now())),
            FollowedDivergences.LIMIT, held -> admits(held, verdict));
      return seen(followed.of(teamSpaceId), command.divergence()).view();
   }

   /**
    * Whether the journal, as it holds now, takes the verdict: not when it repeats
    * the one standing; refused once it holds its limit.
    */
   private static boolean admits(List<DivergenceDecided> held, DivergenceVerdict verdict) {
      if (new DivergenceDecisions(held).repeats(verdict)) {
         return false;
      }
      if (held.size() >= FollowedDivergences.LIMIT) {
         throw new DivergenceDecisionsFull(FollowedDivergences.LIMIT);
      }
      return true;
   }

   private static FollowedDivergence seen(FollowedDivergences.Followed team, DivergenceReference reference) {
      return team.find(reference).orElseThrow(() -> new DivergenceNotFound(reference.operation()));
   }
}
