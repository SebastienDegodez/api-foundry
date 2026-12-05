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
 * never wait on it. Shared by the handlers that take it. A lock is kept only
 * while someone holds or awaits it: the proposals done with leave nothing
 * behind.
 */
public final class ProposalLocks {
   private final Map<String, Held> locks = new ConcurrentHashMap<>();

   /** Runs this under the lock of that proposal of that team space. */
   public <T> T under(ProposalId proposal, TeamSpaceId teamSpace, Supplier<T> work) {
      String key = teamSpace.value() + "\n" + proposal.value();
      Held held = locks.compute(key, (taken, current) -> (current == null ? new Held() : current).taken());
      held.lock().lock();
      try {
         return work.get();
      } finally {
         held.lock().unlock();
         locks.computeIfPresent(key, (taken, current) -> current.released() ? null : current);
      }
   }

   /** Runs this under the lock of that proposal of that team space. */
   public void run(ProposalId proposal, TeamSpaceId teamSpace, Runnable work) {
      under(proposal, teamSpace, () -> {
         work.run();
         return null;
      });
   }

   /** How many proposals keep a lock now: those held or awaited. */
   int held() {
      return locks.size();
   }

   /** A lock and how many hold or await it, changed only inside the map. */
   private static final class Held {
      private final ReentrantLock lock = new ReentrantLock();
      private int holders;

      ReentrantLock lock() {
         return lock;
      }

      Held taken() {
         holders++;
         return this;
      }

      /** One holder fewer: whether none is left. */
      boolean released() {
         holders--;
         return holders == 0;
      }
   }
}
