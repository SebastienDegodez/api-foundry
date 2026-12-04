package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.api.TeamTransitions.TeamTransitionView;
import io.github.qa.foundry.application.teamcontext.port.TeamTransitionFiles;
import io.github.qa.foundry.application.teamcontext.port.TeamTransitionFiles.DeclaredTransition;
import java.util.Objects;
import java.util.stream.Stream;

/**
 * Handles {@link RetrieveTeamTransitions} from the team space's own
 * {@code .foundry/dictionaries/transitions.yaml}, read again on every call
 * (E3.5, §14): at most {@value #MOST_TRANSITIONS} entries, each a field, a from
 * and a to state of at most {@value #LONGEST_TEXT} characters; an entry missing
 * one of them, over these bounds, or whose from and to states are the same, is
 * skipped alone.
 */
public final class RetrieveTeamTransitionsHandler {
   static final int MOST_TRANSITIONS = 200;
   static final int LONGEST_TEXT = 100;

   private final TeamTransitionFiles files;

   public RetrieveTeamTransitionsHandler(TeamTransitionFiles files) {
      this.files = files;
   }

   public TeamTransitions handle(RetrieveTeamTransitions query) {
      return new TeamTransitions(
            files.transitions(query.teamSpaceId()).stream().filter(RetrieveTeamTransitionsHandler::readable)
                  .limit(MOST_TRANSITIONS).map(RetrieveTeamTransitionsHandler::view).toList());
   }

   private static boolean readable(DeclaredTransition transition) {
      return Stream.of(transition.field(), transition.from(), transition.to()).allMatch(
            RetrieveTeamTransitionsHandler::written) && !transition.from().strip().equals(transition.to().strip());
   }

   private static boolean written(String text) {
      return Objects.nonNull(text) && !text.isBlank() && text.length() <= LONGEST_TEXT;
   }

   private static TeamTransitionView view(DeclaredTransition transition) {
      return new TeamTransitionView(transition.field().strip(), transition.from().strip(), transition.to().strip());
   }
}
