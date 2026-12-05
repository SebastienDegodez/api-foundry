package io.github.qa.foundry.application.proposal;

import io.github.qa.foundry.application.teamcontext.AdminBindings;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.proposal.api.CheckDelivery;
import io.github.qa.foundry.application.proposal.api.CheckDeliveryHandler;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.CorrectItem;
import io.github.qa.foundry.application.proposal.command.CorrectItemHandler;
import io.github.qa.foundry.domain.proposal.Correction;
import io.github.qa.foundry.domain.proposal.ConformanceFindings;
import io.github.qa.foundry.domain.proposal.ExampleEditing;
import io.github.qa.foundry.domain.proposal.ValueEdit;
import io.github.qa.foundry.application.proposal.query.ValidateEditedValue;
import io.github.qa.foundry.application.proposal.query.ValidateEditedValueHandler;
import io.github.qa.foundry.application.proposal.command.RejectItem;
import io.github.qa.foundry.application.proposal.command.RejectItemHandler;
import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.proposal.Reviewer;
import java.time.Instant;
import io.github.qa.foundry.application.proposal.command.ApproveProposal;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescription;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.command.OpenPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenPullRequestHandler;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchive;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchiveHandler;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescription;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.query.PreviewDelivery;
import io.github.qa.foundry.application.proposal.query.PreviewDeliveryHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.ReportOperationCoverage;
import io.github.qa.foundry.application.proposal.query.ReportOperationCoverageHandler;
import io.github.qa.foundry.application.proposal.query.ReportScenarioTraces;
import io.github.qa.foundry.application.proposal.query.ReportScenarioTracesHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveSourceContract;
import io.github.qa.foundry.application.proposal.query.RetrieveSourceContractHandler;
import io.github.qa.foundry.application.proposal.query.ExportDelivery;
import io.github.qa.foundry.application.proposal.query.ExportDeliveryHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;
import org.junit.jupiter.api.function.Executable;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * One convention for an absent proposal (P-I4): every use case that names a
 * proposal refuses with ProposalNotFound. No scenario of story #23 names an
 * absent proposal; nor does story #30, nor #31.
 */
class AbsentProposalTest {
   private static final ProposalId ABSENT = new ProposalId("absent-proposal");
   private static final TeamSpaceId TEAM_SPACE = new TeamSpaceId("default");
   private static final ProposalRepository NO_PROPOSAL = new ProposalRepository() {
      @Override
      public java.util.List<Proposal> allIn(TeamSpaceId teamSpaceId) {
         return java.util.List.of();
      }

      @Override
      public Optional<Proposal> find(ProposalId id, TeamSpaceId teamSpaceId) {
         return Optional.empty();
      }

      @Override
      public void save(Proposal proposal) {
         throw new AssertionError("nothing is saved for an absent proposal");
      }
   };
   private static final UnitOfWork NOTHING_COMMITTED = proposal -> {
      throw new AssertionError("nothing is committed for an absent proposal");
   };
   private static final DeliveryChecks NOTHING_CHECKED = candidate -> {
      throw new AssertionError("nothing is checked for an absent proposal");
   };
   private static final DeliveryGate NOTHING_LEAVES = DeliveryGates.gate((files, rejected) -> {
      throw new AssertionError("nothing is filtered for an absent proposal");
   }, NOTHING_CHECKED);

   private static final DecisionJournal NOTHING_JOURNALED = new DecisionJournal() {
      @Override
      public void record(TeamSpaceId teamSpaceId, ProposalItemDecided decided) {
         throw new AssertionError("nothing is journaled for an absent proposal");
      }

      @Override
      public List<ProposalItemDecided> decisions(TeamSpaceId teamSpaceId) {
         return List.of();
      }
   };
   private static final DecisionClock ANY_TIME = () -> Instant.parse("2026-11-16T10:30:00Z");

   static Stream<Arguments> useCases() {
      ReviewItemKey key = new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal"));
      return Stream.of(
            Arguments.of("AcceptItem",
                  attempt(() -> new AcceptItemHandler(NO_PROPOSAL, NOTHING_COMMITTED, NOTHING_JOURNALED, ANY_TIME)
                        .handle(new AcceptItem(ABSENT, TEAM_SPACE, key, new Reviewer("Claire"))))),
            Arguments.of("RejectItem",
                  attempt(() -> new RejectItemHandler(NO_PROPOSAL, NOTHING_COMMITTED, NOTHING_JOURNALED, ANY_TIME)
                        .handle(new RejectItem(ABSENT, TEAM_SPACE, key, new Reviewer("Karim"),
                              new DecisionReason("doublon"))))),
            Arguments.of("CorrectItem",
                  attempt(() -> new CorrectItemHandler(NO_PROPOSAL, NOTHING_COMMITTED, NOTHING_JOURNALED, ANY_TIME,
                        new ExampleEditing((delivery, item, edit) -> ConformanceFindings.none(),
                              (files, item, correction) -> files))
                        .handle(new CorrectItem(ABSENT, TEAM_SPACE, key, new Reviewer("Claire"),
                              new Correction("request.body.price", "0.10"))))),
            Arguments.of("ValidateEditedValue", attempt(() -> new ValidateEditedValueHandler(NO_PROPOSAL,
                  (delivery, item, edit) -> ConformanceFindings.none())
                  .handle(new ValidateEditedValue(ABSENT, TEAM_SPACE, key, new ValueEdit("request.body.size", "XL"))))),
            Arguments.of("ApproveProposal",
                  attempt(() -> new ApproveProposalHandler(NO_PROPOSAL, NOTHING_COMMITTED, NOTHING_LEAVES)
                        .handle(new ApproveProposal(ABSENT, TEAM_SPACE)))),
            Arguments.of("EditPullRequestDescription",
                  attempt(() -> new EditPullRequestDescriptionHandler(NO_PROPOSAL, NOTHING_COMMITTED)
                        .handle(new EditPullRequestDescription(ABSENT, TEAM_SPACE, "foundry: examples", "")))),
            Arguments.of("OpenPullRequest",
                  attempt(() -> new OpenPullRequestHandler(NO_PROPOSAL, NOTHING_COMMITTED, NOTHING_LEAVES, delivery -> {
                     throw new AssertionError("nothing is sent to the forge for an absent proposal");
                  }, AdminBindings.declaredAndBound(teamSpace -> {
                     throw new AssertionError("no repository access is asked for an absent proposal");
                  }), new IdentifyRepositoryOwnerHandler(RepositoryOwners::none)).handle(new OpenPullRequest(ABSENT,
                        TEAM_SPACE, RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main"),
                        new Reviewer("Karim"))))),
            Arguments.of("PreviewDelivery",
                  attempt(() -> new PreviewDeliveryHandler(NO_PROPOSAL, NOTHING_LEAVES)
                        .handle(new PreviewDelivery(ABSENT, TEAM_SPACE)))),
            Arguments.of("CheckDelivery",
                  attempt(() -> new CheckDeliveryHandler(NO_PROPOSAL, NOTHING_LEAVES)
                        .handle(new CheckDelivery(ABSENT.value(), TEAM_SPACE)))),
            Arguments.of("RetrieveProposal", attempt(
                  () -> new RetrieveProposalHandler(NO_PROPOSAL).handle(new RetrieveProposal(ABSENT, TEAM_SPACE)))),
            Arguments.of("DownloadExamplesArchive",
                  attempt(() -> new DownloadExamplesArchiveHandler(NO_PROPOSAL, files -> {
                     throw new AssertionError("nothing is packed for an absent proposal");
                  }).handle(new DownloadExamplesArchive(ABSENT, TEAM_SPACE)))),
            Arguments.of("ReportOperationCoverage",
                  attempt(() -> new ReportOperationCoverageHandler(NO_PROPOSAL).handle(
                        new ReportOperationCoverage(ABSENT, TEAM_SPACE, List.of(new OperationKey("GET /pastry")))))),
            Arguments.of("RetrieveSourceContract",
                  attempt(() -> new RetrieveSourceContractHandler(NO_PROPOSAL)
                        .handle(new RetrieveSourceContract(ABSENT, TEAM_SPACE)))),
            Arguments.of("ReportScenarioTraces",
                  attempt(() -> new ReportScenarioTracesHandler(NO_PROPOSAL)
                        .handle(new ReportScenarioTraces(ABSENT, TEAM_SPACE)))),
            Arguments.of("ExportDelivery",
                  attempt(() -> new ExportDeliveryHandler(NO_PROPOSAL, NOTHING_LEAVES, files -> {
                     throw new AssertionError("nothing is packed for an absent proposal");
                  }).handle(new ExportDelivery(ABSENT, TEAM_SPACE)))),
            Arguments.of("PreparePullRequestDescription", attempt(
                  () -> new PreparePullRequestDescriptionHandler(NO_PROPOSAL, DeliveryGates.descriptions(teamSpace -> {
                     throw new AssertionError("no language is asked for an absent proposal");
                  })).handle(new PreparePullRequestDescription(ABSENT, TEAM_SPACE)))));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("useCases")
   void refusesAnAbsentProposal(String useCase, Executable call) {
      ProposalNotFound refusal = assertThrows(ProposalNotFound.class, call);

      assertEquals(ABSENT, refusal.proposalId());
   }

   private static Executable attempt(Executable call) {
      return call;
   }
}
