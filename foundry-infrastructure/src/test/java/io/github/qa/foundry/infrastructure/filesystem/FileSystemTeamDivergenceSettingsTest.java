package io.github.qa.foundry.infrastructure.filesystem;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.design.ContractUpdateMode;
import io.github.qa.foundry.domain.design.DivergenceHandling;
import io.github.qa.foundry.domain.design.DivergenceMode;
import io.github.qa.foundry.domain.design.DivergenceRule;
import io.github.qa.foundry.domain.design.RuleTreatment;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Map;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The block {@code divergences} of a team's {@code config.yaml} (E2.6, E2.10,
 * E2.13, PRD §10): its mode, update mode, rule treatments and overrides per
 * API, each key falling back to its default, never refused.
 */
class FileSystemTeamDivergenceSettingsTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final ApiIdentity PASTRY = ApiIdentity.of("API Pastry", "2.0");

   @TempDir
   Path directory;

   @Test
   void readsTheModeTheUpdateTheRulesAndTheOverrides() throws IOException {
      write("seed: 4211\ndivergences:\n  mode: pr-only\n  update: add-new\n  rules:\n"
            + "    header-not-declared: ignore\n    status-not-declared: require-decision\n  apis:\n"
            + "    - api: API Pastry\n      version: \"2.0\"\n      mode: alert-and-pr\n");

      DivergenceHandling handling = handling();

      assertEquals(DivergenceMode.PULL_REQUEST_ONLY, handling.modes().team());
      assertEquals(Map.of(PASTRY, DivergenceMode.ALERT_AND_PULL_REQUEST), handling.modes().apis());
      assertEquals(ContractUpdateMode.ADD_NEW, handling.policy().update());
      assertEquals(Map.of(DivergenceRule.HEADER_NOT_DECLARED, RuleTreatment.IGNORE, DivergenceRule.STATUS_NOT_DECLARED,
            RuleTreatment.REQUIRE_DECISION), handling.policy().treatments().values());
   }

   @Test
   void aTeamWithoutConfigurationOrWithoutBlockGetsTheDefaults() throws IOException {
      assertEquals(DivergenceHandling.standard(), handling());
      write("seed: 4211\n");
      assertEquals(DivergenceHandling.standard(), handling());
      write("");
      assertEquals(DivergenceHandling.standard(), handling());
   }

   @Test
   void anUnknownValueFallsBackToItsDefault() throws IOException {
      write("divergences:\n  mode: merge-anyway\n  update: [add-new]\n  rules:\n    no-such-rule: ignore\n"
            + "    header-not-declared: mute\n    field-not-declared: \" ignore \"\n  apis:\n"
            + "    - api: API Pastry\n      mode: pr-only\n    - version: \"2.0\"\n      mode: pr-only\n"
            + "    - api: API Pastry\n      version: \"2.0\"\n      mode: never\n"
            + "    - api: \"\"\n      version: \"2.0\"\n      mode: pr-only\n"
            + "    - api: API Pastry\n      version: \"2.0\"\n      mode: pr-only\n"
            + "    - api: API Pastry\n      version: \"2.0\"\n      mode: alert-and-pr\n");

      DivergenceHandling handling = handling();

      assertEquals(DivergenceMode.ALERT_PULL_REQUEST_ON_DEMAND, handling.modes().team());
      assertEquals(ContractUpdateMode.DOCUMENTED_ONLY, handling.policy().update());
      assertEquals(Map.of(DivergenceRule.FIELD_NOT_DECLARED, RuleTreatment.IGNORE),
            handling.policy().treatments().values());
      assertEquals(Map.of(PASTRY, DivergenceMode.PULL_REQUEST_ONLY), handling.modes().apis());
   }

   @Test
   void blocksOfTheWrongShapeReadAsDefaults() throws IOException {
      write("divergences:\n  rules: [header-not-declared]\n  apis:\n    api: API Pastry\n");

      assertEquals(DivergenceHandling.standard(), handling());
   }

   @Test
   void readsAtMostOneHundredOverridesAndSixtyFourRules() throws IOException {
      String apis = IntStream.rangeClosed(1, 120)
            .mapToObj(index -> "    - api: API " + index + "\n      version: \"1.0\"\n      mode: pr-only\n")
            .collect(Collectors.joining());
      String rules = IntStream.rangeClosed(1, 70).mapToObj(index -> "    rule-" + index + ": ignore\n")
            .collect(Collectors.joining()) + "    header-not-declared: ignore\n";
      write("divergences:\n  rules:\n" + rules + "  apis:\n" + apis);

      DivergenceHandling handling = handling();

      assertEquals(100, handling.modes().apis().size());
      assertEquals(DivergenceMode.PULL_REQUEST_ONLY, handling.modes().of(ApiIdentity.of("API 100", "1.0")));
      assertEquals(DivergenceMode.ALERT_PULL_REQUEST_ON_DEMAND, handling.modes().of(ApiIdentity.of("API 101", "1.0")));
      assertEquals(Map.of(), handling.policy().treatments().values());
   }

   @Test
   void aConfigurationLinkedOutsideItsTeamSpaceReadsAsDefaults() throws IOException {
      Path elsewhere = directory.resolve("claims-team").resolve("config.yaml");
      Files.createDirectories(elsewhere.getParent());
      Files.writeString(elsewhere, "divergences:\n  mode: pr-only\n");
      Path link = directory.resolve(PAYMENTS.value()).resolve(".foundry").resolve("config.yaml");
      Files.createDirectories(link.getParent());
      Files.createSymbolicLink(link, elsewhere);

      assertEquals(DivergenceHandling.standard(), handling());
   }

   private DivergenceHandling handling() {
      return new FileSystemTeamFolder(directory).handlingOf(PAYMENTS);
   }

   private void write(String content) throws IOException {
      Path file = directory.resolve(PAYMENTS.value()).resolve(".foundry").resolve("config.yaml");
      Files.createDirectories(file.getParent());
      Files.writeString(file, content);
   }
}
