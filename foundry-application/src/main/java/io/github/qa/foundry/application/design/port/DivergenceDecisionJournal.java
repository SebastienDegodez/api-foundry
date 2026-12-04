package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.DivergenceDecided;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.function.Predicate;

/**
 * The divergence decisions of each team space, an append-only journal (E2.10,
 * principle 1, PRD §11 Audit): a team space reads only its own (§11 Isolation).
 */
public interface DivergenceDecisionJournal {
   /**
    * Keeps this decision in the team space's journal when what the journal holds
    * (at most the {@code limit} first, read as {@link #decisions} reads them)
    * admits it, and answers whether it was kept. The read and the append are one
    * step under the journal's lock, so that two replicas deciding at once never
    * keep a repeated decision twice nor go past the limit; a refusal the check
    * raises leaves the journal as it was.
    */
   boolean record(TeamSpaceId teamSpaceId, DivergenceDecided decided, int limit,
         Predicate<List<DivergenceDecided>> admits);

   /**
    * The decisions the team space's journal holds, in the order they were kept; at
    * most the {@code limit} first, a line it cannot read left out.
    */
   List<DivergenceDecided> decisions(TeamSpaceId teamSpaceId, int limit);
}
