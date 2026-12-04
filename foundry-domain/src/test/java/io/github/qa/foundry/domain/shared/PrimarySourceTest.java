package io.github.qa.foundry.domain.shared;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The primary source a team designates (E2.4, PRD §10): the repository unless
 * Microcks.
 */
class PrimarySourceTest {
   @Test
   void microcksWhateverItsCaseDesignatesMicrocksAndAnythingElseTheRepository() {
      assertEquals(
            List.of(PrimarySource.MICROCKS, PrimarySource.MICROCKS, PrimarySource.GIT, PrimarySource.MICROCKS,
                  PrimarySource.GIT, PrimarySource.GIT),
            List.of(PrimarySource.designated("microcks"), PrimarySource.designated(" microcks "),
                  PrimarySource.designated("git"), PrimarySource.designated("Microcks"),
                  PrimarySource.designated("GIT"), PrimarySource.designated("")));
      assertEquals(List.of(Optional.of(PrimarySource.GIT), Optional.empty()),
            List.of(PrimarySource.named(" Git "), PrimarySource.named("gitlab")));
      assertEquals(List.of("microcks", "git"),
            List.of(PrimarySource.MICROCKS.identifier(), PrimarySource.GIT.identifier()));
   }
}
