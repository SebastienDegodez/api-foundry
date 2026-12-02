package io.github.qa.foundry.application.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.ApproveProposal;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.Provenance;
import io.github.qa.foundry.domain.proposal.ReviewItem;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.function.BiConsumer;
import java.util.stream.Stream;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * A decision is saved through the repository: the in-memory store of the
 * scenarios holds the same instance, so they cannot tell a saved decision from
 * a lost one (branch_unreachable_via_AC).
 */
class DecisionsAreSavedTest {
   private static final ProposalId PROPOSAL = new ProposalId("proposal-1");
   private static final TeamSpaceId TEAM_SPACE = new TeamSpaceId("default");
   private static final ReviewItemKey LIST_PASTRIES = new ReviewItemKey(new OperationKey("GET /pastry"), "nominal");

   static Stream<Arguments> decisions() {
      BiConsumer<ProposalRepository, Proposal> accept = (proposals, proposal) -> new AcceptItemHandler(proposals)
            .handle(new AcceptItem(PROPOSAL, TEAM_SPACE, LIST_PASTRIES));
      BiConsumer<ProposalRepository, Proposal> approve = (proposals, proposal) -> {
         proposal.accept(LIST_PASTRIES);
         new ApproveProposalHandler(proposals).handle(new ApproveProposal(PROPOSAL, TEAM_SPACE));
      };
      return Stream.of(Arguments.of("AcceptItem", accept), Arguments.of("ApproveProposal", approve));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("decisions")
   void savesTheDecidedProposal(String useCase, BiConsumer<ProposalRepository, Proposal> decide) {
      Proposal proposal = Proposal.submit(PROPOSAL, TEAM_SPACE,
            new ProposedContent(new ProposalSubject("API Pastry", "2.0", "api-pastry-2.0"), List.of()),
            List.of(ReviewItem.pending(LIST_PASTRIES, new Provenance("nominal"))));
      List<Proposal> saved = new ArrayList<>();
      ProposalRepository proposals = new ProposalRepository() {
         @Override
         public Optional<Proposal> find(ProposalId id, TeamSpaceId teamSpaceId) {
            return Optional.of(proposal);
         }

         @Override
         public void save(Proposal decided) {
            saved.add(decided);
         }
      };

      decide.accept(proposals, proposal);

      assertEquals(List.of(proposal), saved);
   }
}
