package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.DivergenceDecisionJournal;
import io.github.qa.foundry.application.design.port.TeamDivergenceSettings;
import java.util.List;

/** Handles {@link ListDivergenceFollowUps} (E2.6, E2.10). Not delivered yet. */
public final class ListDivergenceFollowUpsHandler {
   public ListDivergenceFollowUpsHandler(ListFieldDivergencesHandler divergences, TeamDivergenceSettings settings,
         DivergenceDecisionJournal journal) {
   }

   public DivergenceFollowUps handle(ListDivergenceFollowUps query) {
      return new DivergenceFollowUps("", "", List.of(), List.of(), List.of(), 0);
   }
}
