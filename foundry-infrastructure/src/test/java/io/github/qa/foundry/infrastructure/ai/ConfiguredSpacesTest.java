package io.github.qa.foundry.infrastructure.ai;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.EnabledSpaces;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The team spaces an instance setting enables a provider for (E4.5, story #57
 * AC-01, AC-02): {@code *}, or team spaces separated by commas.
 */
class ConfiguredSpacesTest {
   private static final String SETTING = "foundry.ai.openai.spaces";

   @Test
   void aStarIsEveryTeamSpace() {
      assertEquals(EnabledSpaces.every(), ConfiguredSpaces.of(SETTING, " * "));
   }

   @Test
   void namesAreTheTeamSpacesNamedOnce() {
      assertEquals(EnabledSpaces.only(List.of(new TeamSpaceId("payments-team"), new TeamSpaceId("claims-team"))),
            ConfiguredSpaces.of(SETTING, "payments-team, claims-team,,payments-team"));
   }

   @Test
   void nothingIsNoTeamSpace() {
      assertEquals(EnabledSpaces.only(List.of()), ConfiguredSpaces.of(SETTING, ""));
      assertEquals(EnabledSpaces.only(List.of()), ConfiguredSpaces.of(SETTING, null));
   }

   @Test
   void anEntryThatIsNotATeamSpaceStopsTheStartNamingTheSetting() {
      IllegalArgumentException refused = assertThrows(IllegalArgumentException.class,
            () -> ConfiguredSpaces.of(SETTING, "payments-team, Claims Team"));

      assertTrue(refused.getMessage().contains(SETTING), refused.getMessage());
      assertTrue(refused.getMessage().contains("Claims Team"), refused.getMessage());
   }
}
