package io.github.qa.foundry.application.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.proposal.port.AcceptanceSetting;
import io.github.qa.foundry.application.proposal.port.ReviewThreshold;
import io.github.qa.foundry.application.proposal.port.TeamAcceptanceRules;
import io.github.qa.foundry.application.teamcontext.api.AutomaticAcceptanceSetting;
import io.github.qa.foundry.application.teamcontext.api.ConfidenceThresholdSetting;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAutomaticAcceptance;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAutomaticAcceptanceHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveConfidenceThreshold;
import io.github.qa.foundry.application.teamcontext.api.RetrieveConfidenceThresholdHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.proposal.AcceptanceRule;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.math.BigDecimal;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * A {@code config.yaml} that exists but cannot be read as the team space's own
 * UTF-8 text (a link out of its folder, other bytes) makes the threshold
 * invalid and allows no automatic acceptance (E4.3, E5.3); deny by default.
 */
class AutomaticAcceptanceSettingTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");

   @Test
   void anUnreadableConfigurationMakesTheThresholdInvalidAndAllowsNothing() {
      Files unreadable = new Files(Optional.empty(), true);

      ConfidenceThresholdSetting threshold = new RetrieveConfidenceThresholdHandler(unreadable)
            .handle(new RetrieveConfidenceThreshold(PAYMENTS));
      AutomaticAcceptanceSetting setting = new RetrieveAutomaticAcceptanceHandler(unreadable)
            .handle(new RetrieveAutomaticAcceptance(PAYMENTS));

      assertFalse(threshold.valid());
      assertFalse(setting.allowed());
   }

   @Test
   void anAbsentConfigurationAllowsNothingWithAValidDefaultThreshold() {
      AutomaticAcceptanceSetting setting = new RetrieveAutomaticAcceptanceHandler(new Files(Optional.empty(), false))
            .handle(new RetrieveAutomaticAcceptance(PAYMENTS));

      assertTrue(setting.threshold().valid());
      assertFalse(setting.allowed());
   }

   @Test
   void theRuleExistsOnlyWhenAllowedWithAValidThreshold() {
      ReviewThreshold ninety = new ReviewThreshold(new BigDecimal("0.90"), true);

      assertEquals(Optional.of(new AcceptanceRule(new BigDecimal("0.90"))), new AcceptanceSetting(true, ninety).rule());
      assertEquals(Optional.empty(), new AcceptanceSetting(false, ninety).rule());
      assertEquals(Optional.empty(), new AcceptanceSetting(true, new ReviewThreshold(ninety.value(), false)).rule());
      assertEquals(Optional.empty(), TeamAcceptanceRules.DENIED.of(PAYMENTS).rule());
   }

   private record Files(Optional<String> text, boolean unreadable) implements TeamFolderFiles {
      @Override
      public Optional<String> dictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) {
         return Optional.empty();
      }

      @Override
      public Optional<String> configurationText(TeamSpaceId teamSpaceId) {
         return text;
      }

      @Override
      public boolean configurationUnreadable(TeamSpaceId teamSpaceId) {
         return unreadable;
      }

      @Override
      public TeamDictionary readDictionary(DictionaryName dictionary, String text) {
         throw new UnsupportedOperationException();
      }
   }
}
