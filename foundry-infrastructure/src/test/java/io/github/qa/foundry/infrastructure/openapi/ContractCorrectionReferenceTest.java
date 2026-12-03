package io.github.qa.foundry.infrastructure.openapi;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.contract.port.EditedContract;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.CorrectionPlan;
import io.github.qa.foundry.domain.contract.ContractCorrector;
import io.github.qa.foundry.domain.contract.FindingCorrection;
import io.github.qa.foundry.domain.contract.Ruleset;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.ArrayList;
import java.util.List;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * The acceptance criteria of the minimal patch (E1.9, E1.15), line by line,
 * with the real outline reader, the ruleset {@code foundry v1}, the domain's
 * corrections and the YAML editor, on the reference contract
 * {@code reference/order-api-1.3-correction/openapi.yaml}: every line before
 * and after the correction is compared.
 */
class ContractCorrectionReferenceTest {
   private static final String DATASET = "src/test/resources/reference/order-api-1.3-correction/";
   private static final String ADRESS = "#/components/schemas/Adress";
   private static final String ADDRESS = "#/components/schemas/Address";

   private final YamlContractOutlines outlines = new YamlContractOutlines();
   private final YamlContractEditor editor = new YamlContractEditor();

   // AC-01 — Patch minimal (FR-109, FR-115): only the line of the reference
   @Test
   void AC01_theMisspeltReferenceIsCorrectedOnItsOwnLine() {
      String original = withLine(read("openapi.corrected.yaml"), 24, line -> line.replace(ADDRESS, ADRESS));

      String corrected = corrected(original);

      List<String> before = original.lines().toList();
      List<String> after = corrected.lines().toList();
      assertEquals(before.size(), after.size());
      assertEquals(List.of(24), IntStream.range(0, before.size())
            .filter(index -> !before.get(index).equals(after.get(index))).map(index -> index + 1).boxed().toList());
      assertEquals("                  $ref: '#/components/schemas/Address' # where the parcel goes", after.get(23));
   }

   // AC-02 — Commentaires conservés (FR-115): one block added, every comment kept
   @Test
   void AC02_theAddedErrorResponseKeepsEveryComment() {
      String original = withLine(read("openapi.yaml"), 24, line -> line.replace(ADRESS, ADDRESS));

      String corrected = corrected(original);

      List<String> after = new ArrayList<>(corrected.lines().toList());
      assertEquals(List.of("        '400':", "          description: Bad request"), after.subList(36, 38));
      after.subList(36, 38).clear();
      assertEquals(original.lines().toList(), after);
      assertEquals(comments(original), comments(corrected));
   }

   // AC-03 — Extensions et références conservées (FR-115)
   @Test
   void AC03_extensionsAndReferencesAreUnchanged() {
      String original = read("openapi.yaml");

      String corrected = corrected(original);

      assertEquals(read("openapi.corrected.yaml"), corrected);
      List<String> kept = original.lines()
            .filter(line -> line.contains("x-microcks") || line.contains("delay: 200") || line.contains("$ref"))
            .filter(line -> !line.contains(ADRESS)).toList();
      assertEquals(8, kept.size());
      assertEquals(kept, corrected.lines().filter(kept::contains).toList());
   }

   private String corrected(String original) {
      ContractOutline outline = outlines.outline(original);
      CorrectionPlan plan = new ContractCorrector(outline).plan(Ruleset.foundry().audit(outline).findings());
      EditedContract edited = editor.edit(original, plan.edits());
      assertEquals(List.of(), edited.refused());
      assertEquals(plan.values().size(), plan.values().stream().filter(FindingCorrection::corrected).count());
      return edited.revised();
   }

   private static List<String> comments(String text) {
      return text.lines().filter(line -> line.contains("#") && !line.contains("$ref")).toList();
   }

   private static String withLine(String text, int line, java.util.function.UnaryOperator<String> change) {
      List<String> lines = new ArrayList<>(text.lines().toList());
      lines.set(line - 1, change.apply(lines.get(line - 1)));
      return String.join("\n", lines) + "\n";
   }

   private static String read(String file) {
      try {
         return Files.readString(Path.of(DATASET + file));
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }
}
