package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.locks.ReentrantLock;
import java.util.function.Supplier;

/**
 * One lock per proposal of a team space (E4.3): the automatic merge of a
 * proposal and the cancellation of one of its automatic acceptances run one
 * after the other, never interleaved, so that no merge goes out once an
 * acceptance is cancelled; the proposals of other teams and the other proposals
 * never wait on it. Shared by the handlers that take it.
 */
public final class ProposalLocks {
   private final Map<String, ReentrantLock> locks = new ConcurrentHashMap<>();

   /** Runs this under the lock of that proposal of that team space. */
   public <T> T under(ProposalId proposal, TeamSpaceId teamSpace, Supplier<T> work) {
      ReentrantLock lock = locks.computeIfAbsent(teamSpace.value() + "\n" + proposal.value(),
            key -> new ReentrantLock());
      lock.lock();
      try {
         return work.get();
      } finally {
         lock.unlock();
      }
   }

   /** Runs this under the lock of that proposal of that team space. */
   public void run(ProposalId proposal, TeamSpaceId teamSpace, Runnable work) {
      under(proposal, teamSpace, () -> {
         work.run();
         return null;
      });
   }
}
