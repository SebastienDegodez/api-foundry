package io.github.qa.foundry.application.proposal;

import io.github.qa.foundry.application.teamcontext.AdminBindings;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.RejectItem;
import io.github.qa.foundry.application.proposal.command.RejectItemHandler;
import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.ApproveProposal;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescription;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.command.OpenPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenPullRequestHandler;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import java.net.URI;
import io.github.qa.foundry.domain.proposal.CoverageReport;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.Provenance;
import io.github.qa.foundry.domain.proposal.ReviewItem;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * A decided proposal is committed through the unit of work: the in-memory store
 * of the scenarios holds the same instance, so they cannot tell a committed
 * decision from a lost one.
 */
class DecisionsAreCommittedTest {
   private static final ProposalId PROPOSAL = new ProposalId("proposal-1");
   private static final TeamSpaceId TEAM_SPACE = new TeamSpaceId("default");
   private static final ReviewItemKey LIST_PASTRIES = new ReviewItemKey(new OperationKey("GET /pastry"),
         new ItemName("nominal"));

   /** A person's decision, taken through its use case. */
   @FunctionalInterface
   interface UseCaseDecision {
      void take(ProposalRepository proposals, UnitOfWork unitOfWork, Proposal proposal);
   }

   static Stream<Arguments> decisions() {
      UseCaseDecision accept = (proposals, unitOfWork,
            proposal) -> new AcceptItemHandler(proposals, unitOfWork, new InMemoryDecisionJournal(),
                  new FixedDecisionClock())
                  .handle(new AcceptItem(PROPOSAL, TEAM_SPACE, LIST_PASTRIES, new Reviewer("Claire")));
      UseCaseDecision reject = (proposals, unitOfWork,
            proposal) -> new RejectItemHandler(proposals, unitOfWork, new InMemoryDecisionJournal(),
                  new FixedDecisionClock())
                  .handle(new RejectItem(PROPOSAL, TEAM_SPACE, LIST_PASTRIES, new Reviewer("Karim"),
                        new DecisionReason("doublon")));
      UseCaseDecision approve = (proposals, unitOfWork, proposal) -> {
         new AcceptItemHandler(proposals, decided -> {
         }, new InMemoryDecisionJournal(), new FixedDecisionClock())
               .handle(new AcceptItem(PROPOSAL, TEAM_SPACE, LIST_PASTRIES, new Reviewer("Claire")));
         new ApproveProposalHandler(proposals, unitOfWork,
               DeliveryGates.gate(DeliveryGates.KEEP_FILES, new ScriptedDeliveryChecks()))
               .handle(new ApproveProposal(PROPOSAL, TEAM_SPACE));
      };
      UseCaseDecision openPullRequest = (proposals, unitOfWork, proposal) -> {
         new AcceptItemHandler(proposals, decided -> {
         }, new InMemoryDecisionJournal(), new FixedDecisionClock())
               .handle(new AcceptItem(PROPOSAL, TEAM_SPACE, LIST_PASTRIES, new Reviewer("Claire")));
         new OpenPullRequestHandler(proposals, unitOfWork,
               DeliveryGates.gate(DeliveryGates.KEEP_FILES, new ScriptedDeliveryChecks()),
               delivery -> new OpenedPullRequest(URI.create("https://github.com/payments/api-pastry/pull/1"),
                     delivery.branch()),
               AdminBindings.declaredAndBound(teamSpace -> new AllowedRepositories(
                     List.of(new RepositoryName(Forge.GITHUB, "payments/api-pastry")))),
               new IdentifyRepositoryOwnerHandler(RepositoryOwners::none))
               .handle(new OpenPullRequest(PROPOSAL, TEAM_SPACE,
                     RepositoryBranch.of(Forge.GITHUB, "payments/api-pastry", "main"), new Reviewer("Karim")));
      };
      UseCaseDecision edit = (proposals, unitOfWork,
            proposal) -> new EditPullRequestDescriptionHandler(proposals, unitOfWork)
                  .handle(new EditPullRequestDescription(PROPOSAL, TEAM_SPACE, "foundry: examples", "reviewed"));
      return Stream.of(Arguments.of("AcceptItem", accept), Arguments.of("RejectItem", reject),
            Arguments.of("ApproveProposal", approve), Arguments.of("OpenPullRequest", openPullRequest),
            Arguments.of("EditPullRequestDescription", edit));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("decisions")
   void commitsTheDecidedProposal(String useCase, UseCaseDecision decision) {
      Proposal proposal = Proposal.submit(PROPOSAL, TEAM_SPACE,
            new ProposedContent(
                  new ProposalSubject(ApiIdentity.of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
                  new ProposedFiles(List.of()), new CoverageReport(List.of())),
            List.of(ReviewItem.pending(LIST_PASTRIES, new Provenance("nominal"))));
      List<Proposal> committed = new ArrayList<>();
      ProposalRepository proposals = new ProposalRepository() {
         @Override
         public java.util.List<Proposal> allIn(TeamSpaceId teamSpaceId) {
            return java.util.List.of();
         }

         @Override
         public Optional<Proposal> find(ProposalId id, TeamSpaceId teamSpaceId) {
            return Optional.of(proposal);
         }

         @Override
         public void save(Proposal decided) {
            throw new AssertionError("a handler persists through the unit of work");
         }
      };

      decision.take(proposals, committed::add, proposal);

      assertEquals(List.of(proposal), committed);
   }
}
