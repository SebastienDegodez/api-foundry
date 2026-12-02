package io.github.qa.foundry.application.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescription;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.query.PullRequestDescription;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * What a pull request description tells besides its language (story #30
 * scenarios watch the language and the paths): the subject and the number of
 * examples, whatever their decision.
 */
class PullRequestDescriptionTest {
   private static final TeamSpaceId CLAIMS_TEAM = new TeamSpaceId("claims-team");

   @Test
   void describesTheSubjectAndCountsEveryReviewItem() {
      List<Proposal> submitted = new ArrayList<>();
      ProposalRepository proposals = new ProposalRepository() {
         @Override
         public Optional<Proposal> find(ProposalId id, TeamSpaceId teamSpaceId) {
            return submitted.stream().findFirst();
         }

         @Override
         public void save(Proposal proposal) {
            submitted.add(proposal);
         }
      };
      new SubmitProposalHandler(proposals::save)
            .handle(new SubmitProposal("proposal-1", CLAIMS_TEAM, "Claims API", "1.4", "claims-api-1.4",
                  List.of(new SubmittedFile("examples/claims-api-1.4.examples.yaml", "examples")),
                  List.of(new ReviewItemDraft(new OperationKey("GET /claims"), "nominal", "nominal"),
                        new ReviewItemDraft(new OperationKey("POST /claims"), "nominal", "nominal")),
                  List.of(), List.of()));

      PullRequestDescription description = new PreparePullRequestDescriptionHandler(proposals,
            teamSpace -> Language.ENGLISH)
            .handle(new PreparePullRequestDescription(new ProposalId("proposal-1"), CLAIMS_TEAM));

      assertEquals(Language.ENGLISH, description.language());
      assertEquals("Claims API 1.4", description.subject().api().displayName());
      assertEquals(List.of("examples/claims-api-1.4.examples.yaml"), description.filePaths());
      assertEquals(2, description.itemCount());
   }
}
