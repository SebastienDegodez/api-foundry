package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Everything a proposal holds, told to whoever keeps it beyond the process (a
 * store, EP-008-S06, PRD §11 Scalability): unlike a
 * {@link ProposalDescription}, it misses nothing a {@link ProposalRecall} needs
 * to rebuild the same proposal. The calls come in this order: identity,
 * delivery, edited (when a person wrote the text), approved (once approved),
 * each item, notes, notices.
 */
public interface ProposalRecording {
   void identity(ProposalId id, TeamSpaceId teamSpaceId);

   /** What would leave: the submitted delivery, its files as corrected. */
   void delivery(ProposedDelivery proposed);

   /** The pull request text a person wrote (E1.10). */
   void edited(PullRequestText text);

   /** The snapshot frozen at approval (P-I6). */
   void approved(DeliveryContent content);

   void item(ReviewItemKey key, Provenance provenance, Severity severity, Decision decision);

   void notes(List<ProposalNote> notes);

   void notices(List<Notice> notices);
}
