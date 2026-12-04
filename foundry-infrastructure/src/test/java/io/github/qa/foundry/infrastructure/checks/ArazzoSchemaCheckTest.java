package io.github.qa.foundry.infrastructure.checks;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.proposal.CheckFinding;
import io.github.qa.foundry.domain.proposal.CheckOutcome;
import io.github.qa.foundry.domain.proposal.CheckResult;
import io.github.qa.foundry.domain.proposal.DeliveryCheck;
import io.github.qa.foundry.domain.proposal.FindingReason;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The check {@code arazzo-1.1} of E1.10 (E3.3): the Arazzo files against the
 * Arazzo JSON schema, then the workflow and step ids and the step outputs the
 * schema cannot check.
 */
class ArazzoSchemaCheckTest {
   private static final String FILE = "arazzo/payer-une-commande.arazzo.yaml";
   private static final Path REFERENCE = Path
         .of("src/test/resources/reference/arazzo-order-flow/payer-une-commande.arazzo.yaml");

   private final ArazzoSchemaCheck check = new ArazzoSchemaCheck();

   @Test
   void theReferenceWorkflowPasses() throws IOException {
      CheckResult result = check.check(files(Files.readString(REFERENCE)));

      assertEquals(new CheckResult(DeliveryCheck.ARAZZO_VALID, List.of()), result);
   }

   @Test
   void aDeliveryWithoutArazzoFilePasses() {
      assertEquals(CheckOutcome.PASSED,
            check.check(new ProposedFiles(List.of(new ProposedFile("examples/a.examples.yaml", "kind: APIExamples"))))
                  .outcome());
   }

   @Test
   void aDocumentTheSchemaRefusesFails() throws IOException {
      String noInfo = Files.readString(REFERENCE).replace("info:\n  title: Payer une commande\n  version: 1.0.0\n", "")
            .replace("arazzo: 1.1.0", "arazzo: 2.0.0");

      List<CheckFinding> findings = check.check(files(noInfo)).findings();

      assertTrue(
            findings.stream().allMatch(
                  finding -> finding.reason() == FindingReason.SCHEMA_VIOLATION && finding.path().equals(FILE)),
            findings.toString());
      assertTrue(findings.stream().anyMatch(finding -> finding.detail().contains("info")), findings.toString());
      assertTrue(findings.stream().anyMatch(finding -> finding.detail().startsWith("/arazzo")), findings.toString());
   }

   @Test
   void anOutputNoEarlierStepDeclaresAndAStepIdWrittenTwiceFail() throws IOException {
      String broken = Files.readString(REFERENCE)
            .replace("value: $steps.payOrder.outputs.paymentId", "value: $steps.payOrder.outputs.receiptId")
            .replace("stepId: getOrder", "stepId: payOrder");

      List<String> details = check.check(files(broken)).findings().stream().map(CheckFinding::detail).toList();

      assertEquals(List.of("/workflows/payer-une-commande : stepId payOrder is not unique",
            "/workflows/payer-une-commande/getPayment : $steps.payOrder.outputs.receiptId names no output of an earlier step"),
            details);
   }

   @Test
   void aFileThatIsNoYamlMappingFails() {
      assertEquals(List.of(new CheckFinding(FindingReason.SCHEMA_VIOLATION, FILE, "/ : not a mapping")),
            check.check(files("- a\n- b\n")).findings());
      assertEquals(List.of(new CheckFinding(FindingReason.SCHEMA_VIOLATION, FILE, "/ : not YAML")),
            check.check(files("arazzo: [1.1.0\n")).findings());
   }

   private static ProposedFiles files(String content) {
      return new ProposedFiles(List.of(new ProposedFile(FILE, content)));
   }
}
