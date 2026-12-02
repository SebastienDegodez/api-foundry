package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.DecisionStamp;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.Ruling;
import io.github.qa.foundry.domain.proposal.Verdict;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * A person's decision on one item, the way every decision command takes it
 * (E1.13): the proposal decides the item, stamped with its reviewer and the
 * time of the clock, is appended to the team space's journal, then the proposal
 * is committed: a decision the journal could not keep is never committed (PRD
 * §11 Audit). A refused decision appends nothing.
 */
final class ItemDecisions {
   private final ProposalRepository proposals;
   private final UnitOfWork unitOfWork;
   private final DecisionJournal journal;
   private final DecisionClock clock;

   ItemDecisions(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal, DecisionClock clock) {
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
      this.journal = journal;
      this.clock = clock;
   }

   void decide(ProposalId proposalId, TeamSpaceId teamSpaceId, ReviewItemKey key, Verdict verdict, Reviewer reviewer) {
      Proposal proposal = proposals.find(proposalId, teamSpaceId).orElseThrow(() -> new ProposalNotFound(proposalId));
      ProposalItemDecided decided = proposal.decide(key, new Ruling(verdict, new DecisionStamp(reviewer, clock.now())));
      journal.record(teamSpaceId, decided);
      unitOfWork.commit(proposal);
   }
}
