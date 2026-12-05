package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.util.List;
import java.util.stream.Stream;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.CsvSource;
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

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"'confidenceThreshold: 0.90\nautoAccept: true\n' | true",
         "'seed: 1\r\nconfidenceThreshold: 0.90\r\nautoAccept: true\r\n' | true",
         "'confidenceThreshold: 0.90\nautoAccept:\ttrue # team rule\n' | true",
         "'confidenceThreshold: 0.90\nautoAccept:true\n' | false",
         "'confidenceThreshold: 0.90\nautoAccept: true' | true",
         "'---\nconfidenceThreshold: 0.90\nautoAccept: true\n' | true",
         "'# team\n---\nconfidenceThreshold: 0.90\nautoAccept: true\n' | true", "'autoAccept: true\n' | false",
         "'confidenceThreshold: 0.90\nautoAccept: yes\n' | false",
         "'confidenceThreshold: 0.90\nautoAccept: \"true\"\n' | false",
         "'confidenceThreshold: 0.90\nautoAccept: trueish\n' | false",
         "'confidenceThreshold: 0.90\n# autoAccept: true\n' | false",
         "'confidenceThreshold: 0.90\nreview:\n  autoAccept: true\n' | false",
         "'confidenceThreshold: 0.90\nautoAccept: true\nautoAccept: false\n' | false",
         "'confidenceThreshold: 0.90\nautoAccept: false\nautoAccept: true\n' | true",
         "'confidenceThreshold: 0.90\nautoAccept: true\n---\nautoAccept: false\n' | false",
         "'confidenceThreshold: 0.90\nautoAccept: true\n...\n' | false",
         "'confidenceThreshold: 0.90\nautoAccept: true\n--- # next\n' | false", "'' | false"})
   void allowsAutomaticAcceptanceOnlyByTheLastTopLevelAutoAcceptTrueOfASingleDocumentWithAnExplicitThreshold(
         String configuration, boolean allowed) {
      assertEquals(allowed, new ConfigurationText(configuration).allowsAutomaticAcceptance());
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"'confidenceThreshold: 0.90\nautoAccept: true\nautoMerge: true\n' | true",
         "'confidenceThreshold: 0.90\nautoMerge: true # merge too\nautoAccept: true\n' | true",
         "'confidenceThreshold: 0.90\nautoMerge: true\n' | false",
         "'confidenceThreshold: 0.90\nautoAccept: false\nautoMerge: true\n' | false",
         "'autoAccept: true\nautoMerge: true\n' | false", "'confidenceThreshold: 0.90\nautoAccept: true\n' | false",
         "'confidenceThreshold: 0.90\nautoAccept: true\nautoMerge:true\n' | false",
         "'confidenceThreshold: 0.90\nautoAccept: true\nautoMerge: yes\n' | false",
         "'confidenceThreshold: 0.90\nautoAccept: true\nreview:\n  autoMerge: true\n' | false",
         "'confidenceThreshold: 0.90\nautoAccept: true\nautoMerge: true\nautoMerge: false\n' | false",
         "'confidenceThreshold: 0.90\nautoAccept: true\nautoMerge: true\n---\nseed: 1\n' | false"})
   void allowsAutomaticMergeOnlyByTheLastTopLevelAutoMergeTrueWhileAutomaticAcceptanceIsAllowed(String configuration,
         boolean allowed) {
      assertEquals(allowed, new ConfigurationText(configuration).allowsAutomaticMerge());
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

   @ParameterizedTest
   @MethodSource("disabledAlgorithms")
   void readsTheAlgorithmsTheTeamSwitchedOff(String configuration, List<String> disabled) {
      assertEquals(disabled, new ConfigurationText(configuration).disabledAlgorithms());
   }

   static Stream<Arguments> disabledAlgorithms() {
      return Stream.of(Arguments.of("disabledAlgorithms: [state.transitions]\n", List.of("state.transitions")),
            Arguments.of("seed: 1\ndisabledAlgorithms: [boundary.values, \"state.transitions\", 'path.naming' ]\n",
                  List.of("boundary.values", "state.transitions", "path.naming")),
            Arguments.of("disabledAlgorithms:[boundary.values]", List.of("boundary.values")),
            Arguments.of("disabledAlgorithms: []\n", List.of()),
            Arguments.of("disabledAlgorithms: [boundary.values,,]\n", List.of("boundary.values")),
            Arguments.of("disabledAlgorithms: [a]\ndisabledAlgorithms: [b]\n", List.of("b")),
            Arguments.of("generation:\n  disabledAlgorithms: [boundary.values]\n", List.of()),
            Arguments.of("disabledAlgorithms: boundary.values\n", List.of()), Arguments.of("", List.of()));
   }
}
