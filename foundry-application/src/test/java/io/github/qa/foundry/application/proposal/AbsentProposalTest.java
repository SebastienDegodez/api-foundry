package io.github.qa.foundry.application.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.proposal.api.CheckDelivery;
import io.github.qa.foundry.application.proposal.api.CheckDeliveryHandler;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.ApproveProposal;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescription;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.port.DeliveryChecks;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchive;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchiveHandler;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescription;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.query.PreviewDelivery;
import io.github.qa.foundry.application.proposal.query.PreviewDeliveryHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Optional;
import java.util.stream.Stream;
import org.junit.jupiter.api.function.Executable;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * One convention for an absent proposal (P-I4): every use case that names a
 * proposal refuses with ProposalNotFound. No scenario of story #23 names an
 * absent proposal; nor does story #30.
 */
class AbsentProposalTest {
   private static final ProposalId ABSENT = new ProposalId("absent-proposal");
   private static final TeamSpaceId TEAM_SPACE = new TeamSpaceId("default");
   private static final ProposalRepository NO_PROPOSAL = new ProposalRepository() {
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

   static Stream<Arguments> useCases() {
      ReviewItemKey key = new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal"));
      return Stream.of(
            Arguments.of("AcceptItem",
                  attempt(() -> new AcceptItemHandler(NO_PROPOSAL, NOTHING_COMMITTED)
                        .handle(new AcceptItem(ABSENT, TEAM_SPACE, key)))),
            Arguments.of("ApproveProposal",
                  attempt(() -> new ApproveProposalHandler(NO_PROPOSAL, NOTHING_COMMITTED, NOTHING_CHECKED)
                        .handle(new ApproveProposal(ABSENT, TEAM_SPACE)))),
            Arguments.of("EditPullRequestDescription",
                  attempt(() -> new EditPullRequestDescriptionHandler(NO_PROPOSAL, NOTHING_COMMITTED)
                        .handle(new EditPullRequestDescription(ABSENT, TEAM_SPACE, "foundry: examples", "")))),
            Arguments.of("PreviewDelivery",
                  attempt(() -> new PreviewDeliveryHandler(NO_PROPOSAL, NOTHING_CHECKED)
                        .handle(new PreviewDelivery(ABSENT, TEAM_SPACE)))),
            Arguments.of("CheckDelivery",
                  attempt(() -> new CheckDeliveryHandler(NO_PROPOSAL, NOTHING_CHECKED)
                        .handle(new CheckDelivery(ABSENT.value(), TEAM_SPACE)))),
            Arguments.of("RetrieveProposal", attempt(
                  () -> new RetrieveProposalHandler(NO_PROPOSAL).handle(new RetrieveProposal(ABSENT, TEAM_SPACE)))),
            Arguments.of("DownloadExamplesArchive",
                  attempt(() -> new DownloadExamplesArchiveHandler(NO_PROPOSAL, files -> {
                     throw new AssertionError("nothing is packed for an absent proposal");
                  }).handle(new DownloadExamplesArchive(ABSENT, TEAM_SPACE)))),
            Arguments.of("PreparePullRequestDescription",
                  attempt(() -> new PreparePullRequestDescriptionHandler(NO_PROPOSAL, teamSpace -> {
                     throw new AssertionError("no language is asked for an absent proposal");
                  }).handle(new PreparePullRequestDescription(ABSENT, TEAM_SPACE)))));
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
