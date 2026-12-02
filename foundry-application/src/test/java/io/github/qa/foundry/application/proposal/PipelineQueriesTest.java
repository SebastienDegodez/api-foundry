package io.github.qa.foundry.application.proposal;

import static org.junit.jupiter.api.Assertions.assertArrayEquals;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.feature.decisionjournal.LineRejectionFilter;
import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.command.RejectItem;
import io.github.qa.foundry.application.proposal.command.RejectItemHandler;
import io.github.qa.foundry.application.proposal.query.DeliveryExport;
import io.github.qa.foundry.application.proposal.query.ExportDelivery;
import io.github.qa.foundry.application.proposal.query.ExportDeliveryHandler;
import io.github.qa.foundry.application.proposal.query.OperationCoverage;
import io.github.qa.foundry.application.proposal.query.OperationCoverageReport;
import io.github.qa.foundry.application.proposal.query.ReportOperationCoverage;
import io.github.qa.foundry.application.proposal.query.ReportOperationCoverageHandler;
import io.github.qa.foundry.application.proposal.query.TechniqueCode;
import io.github.qa.foundry.domain.proposal.ArchiveUnavailable;
import io.github.qa.foundry.domain.proposal.CheckFinding;
import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.DeliveryCheck;
import io.github.qa.foundry.domain.proposal.FindingReason;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.nio.charset.StandardCharsets;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The two queries of a pipeline generation on what a proposal would let out
 * (E1.6, E1.13): the coverage per operation leaves out a rejected item and
 * keeps an operation no item covers; the export leaves out the examples of a
 * rejected item, is not blocked by a flag, and freezes nothing.
 */
class PipelineQueriesTest {
   private static final ProposalId PROPOSAL = new ProposalId("proposal-pipeline-queries");
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final OperationKey LIST = new OperationKey("GET /orders");
   private static final OperationKey CREATE = new OperationKey("POST /orders");
   private static final OperationKey DELETE = new OperationKey("DELETE /orders/{id}");
   private static final OperationKey CANCEL = new OperationKey("POST /orders/{id}/cancel");
   private static final ReviewItemKey REJECTED = new ReviewItemKey(DELETE, new ItemName("declared-error-404"));

   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final LineRejectionFilter rejectionFilter = new LineRejectionFilter();
   private final ScriptedDeliveryChecks checks = new ScriptedDeliveryChecks();

   @Test
   void theCoverageListsTheTechniquesOfTheItemsThatWouldLeaveForEachOperationGiven() {
      submitAndReject();

      OperationCoverageReport report = new ReportOperationCoverageHandler(proposals)
            .handle(new ReportOperationCoverage(PROPOSAL, PAYMENTS, List.of(CANCEL, LIST, CREATE, DELETE)));

      assertEquals(List.of(new OperationCoverage(CANCEL, List.of()),
            new OperationCoverage(LIST, techniques("nominal", "boundary-values")),
            new OperationCoverage(CREATE, techniques("constraint-negative")), new OperationCoverage(DELETE, List.of())),
            report.operations());
      assertEquals(4, report.operationCount());
      assertEquals(1, report.withNominal());
      assertEquals(1, report.withError());
   }

   @Test
   void eachTechniqueOfTheErrorResponsesCountsAsAnError() {
      assertEquals(List.of(true, true, false, false),
            List.of("declared-error", "constraint-negative", "nominal", "boundary-values").stream()
                  .map(technique -> new OperationCoverage(LIST, techniques(technique)).hasError()).toList());
   }

   @Test
   void theExportLeavesOutARejectedExampleIsNotBlockedByAFlagAndFreezesNothing() {
      submitAndReject();
      checks.finds(DeliveryCheck.NO_SECRET,
            new CheckFinding(FindingReason.SECRET_SUSPECTED, "examples/order-api-1.0.examples.yaml", "password"));

      DeliveryExport export = new ExportDeliveryHandler(proposals, DeliveryGates.gate(rejectionFilter, checks),
            files -> "zip".getBytes(StandardCharsets.UTF_8)).handle(new ExportDelivery(PROPOSAL, PAYMENTS));

      assertEquals("order-api-1.0-examples.zip", export.archiveName().value());
      assertEquals(List.of(new ProposedFile("examples/order-api-1.0.examples.yaml", lines(LIST, CREATE))),
            export.files());
      assertArrayEquals("zip".getBytes(StandardCharsets.UTF_8), export.archive());
      export.archive()[0] = 'x';
      assertArrayEquals("zip".getBytes(StandardCharsets.UTF_8), export.archive(), "the export keeps its own bytes");
      assertThrows(ArchiveUnavailable.class, () -> proposals.find(PROPOSAL, PAYMENTS).orElseThrow().approvedSnapshot());
   }

   private void submitAndReject() {
      new SubmitProposalHandler(proposals::save)
            .handle(new SubmitProposal(PROPOSAL.value(), PAYMENTS, "Order API", "1.0", "order-api-1.0",
                  List.of(new SubmittedFile("examples/order-api-1.0.examples.yaml", lines(LIST, CREATE, DELETE))),
                  List.of(new ReviewItemDraft(LIST, "nominal", "nominal"),
                        new ReviewItemDraft(LIST, "boundary.values quantity 1", "boundary-values"),
                        new ReviewItemDraft(LIST, "nominal-required-only", "nominal"),
                        new ReviewItemDraft(CREATE, "constraint-negative-quantity", "constraint-negative"),
                        new ReviewItemDraft(DELETE, REJECTED.itemName().value(), "declared-error"))));
      new RejectItemHandler(proposals, proposals::save, new InMemoryDecisionJournal(), new FixedDecisionClock())
            .handle(new RejectItem(PROPOSAL, PAYMENTS, REJECTED, new Reviewer("Karim"), new DecisionReason("doublon")));
   }

   private static List<TechniqueCode> techniques(String... codes) {
      return List.of(codes).stream().map(TechniqueCode::new).toList();
   }

   /** One line per operation's first item, as the rejection filter reads it. */
   private static String lines(OperationKey... operations) {
      return String.join("\n", List.of(operations).stream().map(PipelineQueriesTest::line).toList());
   }

   private static String line(OperationKey operation) {
      String item = switch (operation.value()) {
         case "GET /orders" -> "nominal";
         case "POST /orders" -> "constraint-negative-quantity";
         default -> REJECTED.itemName().value();
      };
      return LineRejectionFilter.line(new ReviewItemKey(operation, new ItemName(item)));
   }
}
