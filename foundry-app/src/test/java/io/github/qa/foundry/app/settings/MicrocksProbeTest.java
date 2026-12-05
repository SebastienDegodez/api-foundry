package io.github.qa.foundry.app.settings;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.app.settings.MicrocksProbe.MicrocksConnection;
import java.time.Duration;
import java.util.Optional;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * Zone 6 (PRD §19): a {@code foundry.microcks.url} Foundry cannot ask gives an
 * unknown state, never a server error.
 */
class MicrocksProbeTest {

   @ParameterizedTest
   @ValueSource(strings = {"http://bad host", "not a url", "ftp:/no-host"})
   void anAddressFoundryCannotAskGivesAnUnknownState(String url) {
      MicrocksConnection connection = new MicrocksProbe(Optional.of(url), "foundry-reader", Duration.ofMillis(200))
            .connection();

      assertEquals(new MicrocksConnection(true, url, "foundry-reader", null), connection);
   }
}
