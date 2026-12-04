package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.DivergenceDecisionClock;
import io.github.qa.foundry.application.design.port.DivergenceDecisionJournal;
import io.github.qa.foundry.application.design.port.TeamDivergenceSettings;
import io.github.qa.foundry.application.design.query.FollowUpView;
import io.github.qa.foundry.application.design.query.ListFieldDivergencesHandler;
import java.util.Optional;

/** Handles {@link DecideDivergence} (E2.10). Not delivered yet. */
public final class DecideDivergenceHandler {
   public DecideDivergenceHandler(ListFieldDivergencesHandler divergences, TeamDivergenceSettings settings,
         DivergenceDecisionJournal journal, DivergenceDecisionClock clock) {
   }

   public FollowUpView handle(DecideDivergence command) {
      return new FollowUpView(command.divergence(), "", false, "", false, "none", Optional.empty(), Optional.empty());
   }
}
