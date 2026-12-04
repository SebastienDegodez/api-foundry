package io.github.qa.foundry.application.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamTransitions;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamTransitionsHandler;
import io.github.qa.foundry.application.teamcontext.api.TeamTransitions.TeamTransitionView;
import io.github.qa.foundry.application.teamcontext.port.TeamTransitionFiles.DeclaredTransition;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.stream.IntStream;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;

/**
 * The transitions a team declares in
 * {@code .foundry/dictionaries/transitions.yaml} (E3.5, §14), within the bounds
 * of a hostile file: 200 entries, 100 characters a text; an entry over them,
 * missing a part or going nowhere is skipped alone.
 */
class RetrieveTeamTransitionsTest {
   private static final TeamSpaceId TEAM = new TeamSpaceId("orders-team");

   @Test
   void eachEntryIsReadTrimmedInFileOrder() {
      assertEquals(
            List.of(new TeamTransitionView("status", "PENDING", "PAID"),
                  new TeamTransitionView("status", "PENDING", "CANCELLED")),
            read(List.of(new DeclaredTransition(" status ", " PENDING ", " PAID "),
                  new DeclaredTransition("status", "PENDING", "CANCELLED"))));
   }

   @Test
   void anEntryMissingAPartOverTheBoundsOrGoingNowhereIsSkippedAlone() {
      String longest = "x".repeat(100);
      List<DeclaredTransition> transitions = List.of(new DeclaredTransition(null, "A", "B"),
            new DeclaredTransition("status", null, "B"), new DeclaredTransition("status", "A", null),
            new DeclaredTransition(" ", "A", "B"), new DeclaredTransition("status", "", "B"),
            new DeclaredTransition("status", "A", " "), new DeclaredTransition(longest + "x", "A", "B"),
            new DeclaredTransition("status", longest + "x", "B"), new DeclaredTransition("status", "A", longest + "x"),
            new DeclaredTransition("status", "A", " A "), new DeclaredTransition(longest, longest, "B"));

      assertEquals(List.of(new TeamTransitionView(longest, longest, "B")), read(transitions));
   }

   @Test
   void atMostTwoHundredEntriesAreReadTheSkippedOnesNotCounted() {
      List<DeclaredTransition> transitions = Stream
            .concat(Stream.of(new DeclaredTransition("", "A", "B")),
                  IntStream.range(0, 201).mapToObj(index -> new DeclaredTransition("status", "A", "S" + index)))
            .toList();

      List<TeamTransitionView> read = read(transitions);

      assertEquals(200, read.size());
      assertEquals("S199", read.getLast().to());
   }

   private static List<TeamTransitionView> read(List<DeclaredTransition> transitions) {
      return new RetrieveTeamTransitionsHandler(team -> transitions).handle(new RetrieveTeamTransitions(TEAM))
            .transitions();
   }
}
