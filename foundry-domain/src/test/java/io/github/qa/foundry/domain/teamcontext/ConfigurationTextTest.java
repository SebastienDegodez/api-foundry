package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * The confidence threshold of {@code .foundry/config.yaml}, read and revised
 * without touching any other line (E5.3).
 */
class ConfigurationTextTest {
   private static final ConfidenceThreshold NINETY = ConfidenceThreshold.written("0.90");

   @ParameterizedTest
   @MethodSource("thresholds")
   void readsTheTopLevelThreshold(String configuration, String threshold) {
      assertEquals(threshold, new ConfigurationText(configuration).threshold().text());
   }

   static Stream<Arguments> thresholds() {
      return Stream.of(Arguments.of("seed: 4211\nconfidenceThreshold: 0.75\n", "0.75"),
            Arguments.of("confidenceThreshold: \"0.7\"\n", "0.70"),
            Arguments.of("confidenceThreshold: '0.65' # team rule\n", "0.65"), Arguments.of("seed: 4211\n", "0.80"),
            Arguments.of("", "0.80"), Arguments.of("review:\n  confidenceThreshold: 0.5\n", "0.80"));
   }

   @Test
   void aThresholdThatIsNoDecimalIsRefused() {
      assertThrows(ConfidenceThresholdInvalid.class,
            () -> new ConfigurationText("confidenceThreshold: high\n").threshold());
   }

   @Test
   void replacesOnlyTheValueOfTheThresholdLine() {
      ConfigurationText revised = new ConfigurationText(
            "seed: 4211\nconfidenceThreshold: 0.80 # above it, merged\nprLanguage: fr\n").withThreshold(NINETY);

      assertEquals("seed: 4211\nconfidenceThreshold: 0.90 # above it, merged\nprLanguage: fr\n", revised.value());
   }

   @Test
   void replacesAQuotedThreshold() {
      assertEquals("confidenceThreshold: 0.90\n",
            new ConfigurationText("confidenceThreshold: \"0.8\"\n").withThreshold(NINETY).value());
   }

   @Test
   void replacesTheFirstTopLevelKeyOnlyAndKeepsWindowsLineEnds() {
      assertEquals("review:\r\n  confidenceThreshold: 0.5\r\nconfidenceThreshold:\t0.90\r\nseed: 1\r\n",
            new ConfigurationText("review:\r\n  confidenceThreshold: 0.5\r\nconfidenceThreshold:\t0.8\r\nseed: 1\r\n")
                  .withThreshold(NINETY).value());
   }

   @ParameterizedTest
   @MethodSource("absentKeys")
   void addsTheThresholdLineAtTheEndWhenTheKeyIsAbsent(String configuration, String revised) {
      assertEquals(revised, new ConfigurationText(configuration).withThreshold(NINETY).value());
   }

   static Stream<Arguments> absentKeys() {
      return Stream.of(Arguments.of("seed: 4211\n", "seed: 4211\nconfidenceThreshold: 0.90\n"),
            Arguments.of("seed: 4211", "seed: 4211\nconfidenceThreshold: 0.90\n"),
            Arguments.of("", "confidenceThreshold: 0.90\n"),
            Arguments.of("seed: 4211\r\n", "seed: 4211\r\nconfidenceThreshold: 0.90\r\n"), Arguments
                  .of("seed: 4211\r\nprLanguage: fr", "seed: 4211\r\nprLanguage: fr\r\nconfidenceThreshold: 0.90\r\n"));
   }
}
