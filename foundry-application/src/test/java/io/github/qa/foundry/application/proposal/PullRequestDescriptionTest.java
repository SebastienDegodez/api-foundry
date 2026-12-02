package io.github.qa.foundry.application.proposal;

import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.feature.decisionjournal.LineRejectionFilter;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.command.RejectItem;
import io.github.qa.foundry.application.proposal.command.RejectItemHandler;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescription;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.query.PreviewDelivery;
import io.github.qa.foundry.application.proposal.query.PreviewDeliveryHandler;
import io.github.qa.foundry.application.proposal.query.PullRequestDescription;
import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.Severity;
import io.github.qa.foundry.domain.proposal.SourceContract;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * What a pull request description tells besides its language (story #30
 * scenarios watch the language and the paths): the subject and the number of
 * examples that are delivered; a rejected example is neither counted nor listed
 * (E1.13), in the description as in the preview.
 */
class PullRequestDescriptionTest {
   private static final TeamSpaceId CLAIMS_TEAM = new TeamSpaceId("claims-team");

   private final List<Proposal> submitted = new ArrayList<>();
   private final ProposalRepository proposals = new ProposalRepository() {
      @Override
      public java.util.List<Proposal> allIn(TeamSpaceId teamSpaceId) {
         return java.util.List.of();
      }

      @Override
      public Optional<Proposal> find(ProposalId id, TeamSpaceId teamSpaceId) {
         return submitted.stream().findFirst();
      }

      @Override
      public void save(Proposal proposal) {
         submitted.add(proposal);
      }
   };

   @Test
   void describesTheSubjectAndCountsEveryReviewItem() {
      new SubmitProposalHandler(proposals::save)
            .handle(new SubmitProposal("proposal-1", CLAIMS_TEAM, "Claims API", "1.4", "claims-api-1.4",
                  List.of(new SubmittedFile("examples/claims-api-1.4.examples.yaml", "examples")),
                  List.of(new ReviewItemDraft(new OperationKey("GET /claims"), "nominal", "nominal"),
                        new ReviewItemDraft(new OperationKey("POST /claims"), "nominal", "nominal")),
                  List.of(), List.of()));

      PullRequestDescription description = new PreparePullRequestDescriptionHandler(proposals,
            DeliveryGates.descriptions(teamSpace -> Language.ENGLISH))
            .handle(new PreparePullRequestDescription(new ProposalId("proposal-1"), CLAIMS_TEAM));

      assertEquals(Language.ENGLISH, description.language());
      assertEquals("Claims API 1.4", description.subject().api().displayName());
      assertEquals(List.of("examples/claims-api-1.4.examples.yaml"), description.filePaths());
      assertEquals(2, description.itemCount());
   }

   @Test
   void leavesTheRejectedItemsOutOfTheDescriptionAndThePreview() {
      new SubmitProposalHandler(proposals::save)
            .handle(new SubmitProposal("proposal-1", CLAIMS_TEAM, "Claims API", "1.4", "claims-api-1.4",
                  List.of(new SubmittedFile("examples/claims-api-1.4.examples.yaml",
                        "GET /claims nominal\n" + "DELETE /claims/{id} nominal\nPOST /claims nominal")),
                  List.of(draft("GET /claims", "compatible"), draft("DELETE /claims/{id}", "breaking"),
                        draft("POST /claims", "compatible"))));
      new RejectItemHandler(proposals, decided -> {
      }, new InMemoryDecisionJournal(), new FixedDecisionClock()).handle(new RejectItem(new ProposalId("proposal-1"),
            CLAIMS_TEAM, new ReviewItemKey(new OperationKey("DELETE /claims/{id}"), new ItemName("nominal")),
            new Reviewer("Claire"), new DecisionReason("doublon")));

      PullRequestDescription description = new PreparePullRequestDescriptionHandler(proposals,
            DeliveryGates.descriptions(teamSpace -> Language.ENGLISH))
            .handle(new PreparePullRequestDescription(new ProposalId("proposal-1"), CLAIMS_TEAM));
      DeliveryPreview preview = new PreviewDeliveryHandler(proposals,
            DeliveryGates.gate(new LineRejectionFilter(), new ScriptedDeliveryChecks()))
            .handle(new PreviewDelivery(new ProposalId("proposal-1"), CLAIMS_TEAM));

      assertEquals(2, description.itemCount());
      assertEquals(List.of(Severity.COMPATIBLE),
            description.groups().stream().map(PullRequestDescription.SeverityGroup::severity).toList());
      assertEquals(List.of("GET /claims", "POST /claims"),
            description.groups().get(0).changes().stream().map(key -> key.operation().value()).toList());
      assertEquals(List.of("GET /claims", "POST /claims"),
            preview.changes().stream().map(change -> change.item().operation().value()).toList());
      assertEquals(2, preview.files().get(0).addedLines());
   }

   /**
    * A large contract cannot make Foundry's own text break GitHub's limits: the
    * title and body are cut to fit and say so, and the preview still answers.
    */
   @Test
   void aLargeProposalGetsADescriptionWithinGitHubsLimits() {
      String api = "Claims " + "API".repeat(100);
      new SubmitProposalHandler(proposals::save).handle(new SubmitProposal("proposal-1", CLAIMS_TEAM, api, "1.4",
            "claims-api-1.4", List.of(new SubmittedFile("examples/claims-api-1.4.examples.yaml", "examples")),
            IntStream.range(0, 2_000)
                  .mapToObj(index -> new ReviewItemDraft(
                        new OperationKey("DELETE /claims/{id}/" + "segment".repeat(5) + index), "nominal", "nominal",
                        Optional.empty(), List.of(), List.of(), Optional.empty(), Optional.of("breaking")))
                  .toList()));

      PullRequestDescription description = new PreparePullRequestDescriptionHandler(proposals,
            DeliveryGates.descriptions(teamSpace -> Language.ENGLISH))
            .handle(new PreparePullRequestDescription(new ProposalId("proposal-1"), CLAIMS_TEAM));
      DeliveryPreview preview = new PreviewDeliveryHandler(proposals,
            DeliveryGates.gate(DeliveryGates.KEEP_FILES, new ScriptedDeliveryChecks()))
            .handle(new PreviewDelivery(new ProposalId("proposal-1"), CLAIMS_TEAM));

      String title = description.text().title().value();
      String body = description.text().body().value();
      assertTrue(title.length() <= 256 && title.startsWith("Examples for Claims API") && title.endsWith("…"), title);
      assertTrue(body.length() <= 65_536, () -> "length " + body.length());
      assertTrue(body.endsWith("\n\nCut to fit GitHub: the review page shows every change.\n"),
            body.substring(body.length() - 200));
      assertTrue(body.contains("](https://foundry.test/review?proposal=proposal-1#"));
      assertEquals(2_000, preview.changes().size());
   }

   private static ReviewItemDraft draft(String operation, String severity) {
      return new ReviewItemDraft(new OperationKey(operation), "nominal", "nominal", Optional.empty(), List.of(),
            List.of(), Optional.empty(), Optional.of(severity));
   }

   @Test
   void keepsTheContractItsProducerGivesForTheChecks() {
      new SubmitProposalHandler(proposals::save)
            .handle(new SubmitProposal("proposal-1", CLAIMS_TEAM, "Claims API", "1.4", "claims-api-1.4",
                  List.of(new SubmittedFile("examples/claims-api-1.4.examples.yaml", "examples")), List.of(), List.of(),
                  List.of(), List.of(), Optional.of(new SubmittedFile("claims-api-1.4.yaml", "openapi"))));

      assertEquals(Optional.of(new SourceContract("claims-api-1.4.yaml", "openapi")), submitted.get(0)
            .deliveryCandidate(DeliveryGates.KEEP_FILES, proposal -> new PullRequestText("title", "")).contract());
   }
}
