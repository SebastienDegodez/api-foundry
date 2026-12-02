package io.github.qa.foundry.infrastructure.persistence.proposal;

import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.nio.file.Path;
import java.util.List;

/** The decision journal of each team space, one file under a directory. */
public final class FileDecisionJournal implements DecisionJournal {
   public FileDecisionJournal(Path directory) {
   }

   @Override
   public void record(TeamSpaceId teamSpaceId, ProposalItemDecided decided) {
   }

   @Override
   public List<ProposalItemDecided> decisions(TeamSpaceId teamSpaceId) {
      return List.of();
   }
}
