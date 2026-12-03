package io.github.qa.foundry.infrastructure.teamspace;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.TrafficToken;
import io.github.qa.foundry.domain.traffic.TrafficTokenInvalid;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/** The team tokens an administrator issued in a file (E2.7). */
class ConfiguredTrafficTokensTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TrafficToken PAYMENTS_TOKEN = new TrafficToken("fdy_5b0e9c71d4a2e83f2a");

   @TempDir
   Path directory;

   @Test
   void eachTokenDesignatesItsTeamSpace() throws IOException {
      ConfiguredTrafficTokens tokens = read(
            "# issued 2026-12-01\n\npayments-team = fdy_5b0e9c71d4a2e83f2a\n" + "claims-team=fdy_c1a1m5c1a1m5c1a1m5\n");

      assertEquals(Optional.of(PAYMENTS), tokens.teamSpaceOf(PAYMENTS_TOKEN));
      assertEquals(Optional.of(new TeamSpaceId("claims-team")),
            tokens.teamSpaceOf(new TrafficToken("fdy_c1a1m5c1a1m5c1a1m5")));
      assertEquals(Optional.empty(), tokens.teamSpaceOf(new TrafficToken("fdy_5b0e9c71d4a2e83f2b")));
      assertEquals(Optional.of(PAYMENTS_TOKEN), tokens.tokenOf(PAYMENTS));
      assertEquals(Optional.empty(), tokens.tokenOf(new TeamSpaceId("qa-team")));
   }

   @Test
   void withoutFileNoTokenIsIssued() {
      assertEquals(Optional.empty(), ConfiguredTrafficTokens.read(Optional.empty()).teamSpaceOf(PAYMENTS_TOKEN));
   }

   @ParameterizedTest
   @ValueSource(strings = {"fdy_5b0e9c71d4a2e83f2a\n", "=fdy_5b0e9c71d4a2e83f2a\n",
         "payments-team=fdy_5b0e9c71d4a2e83f2a\nclaims-team=fdy_5b0e9c71d4a2e83f2a\n",
         "payments-team=fdy_5b0e9c71d4a2e83f2a\npayments-team=fdy_c1a1m5c1a1m5c1a1m5\n"})
   void aMalformedLineOrATokenIssuedTwiceStopsTheStartWithoutNamingTheToken(String content) {
      IllegalArgumentException refused = assertThrows(IllegalArgumentException.class, () -> read(content));

      assertFalse(refused.getMessage().contains("5b0e9c71"), refused.getMessage());
   }

   @Test
   void anInvalidTokenStopsTheStart() {
      assertThrows(TrafficTokenInvalid.class, () -> read("payments-team=short\n"));
   }

   private ConfiguredTrafficTokens read(String content) throws IOException {
      Path file = directory.resolve("tokens.properties");
      Files.writeString(file, content);
      return ConfiguredTrafficTokens.read(Optional.of(file));
   }
}
