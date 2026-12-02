package io.github.qa.foundry.domain.shared;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.NullSource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * A team space names one team folder and no other (context-map.md § Shared
 * kernel): branches no acceptance criterion reaches.
 */
class TeamSpaceIdTest {

   @ParameterizedTest
   @ValueSource(strings = {"payments-team", "claims-team", "default", "7-team", "a"})
   void aSlugIsATeamSpace(String slug) {
      assertEquals(slug, new TeamSpaceId(slug).value());
   }

   @ParameterizedTest
   @NullSource
   @ValueSource(strings = {"", "-team", "Payments", "../claims-team", "payments team", "payments/team", "équipe"})
   void anythingElseIsRefused(String text) {
      assertThrows(IllegalArgumentException.class, () -> new TeamSpaceId(text));
   }
}
