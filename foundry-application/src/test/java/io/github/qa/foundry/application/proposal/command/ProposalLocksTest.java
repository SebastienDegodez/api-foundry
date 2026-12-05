package io.github.qa.foundry.application.proposal.command;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.concurrent.CountDownLatch;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.atomic.AtomicInteger;
import org.junit.jupiter.api.Test;

class ProposalLocksTest {
   private static final ProposalId PROPOSAL = new ProposalId("7f3a9c2e");
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");

   @Test
   void keepsALockOnlyWhileItIsHeld() {
      ProposalLocks locks = new ProposalLocks();

      int inside = locks.under(PROPOSAL, PAYMENTS, () -> locks.under(PROPOSAL, PAYMENTS, locks::held));

      assertEquals(1, inside);
      assertEquals(0, locks.held());
   }

   @Test
   void releasesTheLockOfAWorkThatFailed() {
      ProposalLocks locks = new ProposalLocks();

      assertThrows(IllegalStateException.class, () -> locks.run(PROPOSAL, PAYMENTS, () -> {
         throw new IllegalStateException("failed");
      }));

      assertEquals(0, locks.held());
   }

   @Test
   void runsTheWorksOfOneProposalOneAfterTheOtherThenForgetsIt() throws InterruptedException {
      ProposalLocks locks = new ProposalLocks();
      CountDownLatch holding = new CountDownLatch(1);
      CountDownLatch release = new CountDownLatch(1);
      AtomicInteger together = new AtomicInteger();
      AtomicInteger most = new AtomicInteger();
      Runnable work = () -> {
         most.accumulateAndGet(together.incrementAndGet(), Math::max);
         together.decrementAndGet();
      };
      Thread first = Thread.ofPlatform().start(() -> locks.run(PROPOSAL, PAYMENTS, () -> {
         work.run();
         holding.countDown();
         awaitQuietly(release);
      }));
      holding.await(5, TimeUnit.SECONDS);
      Thread second = Thread.ofPlatform().start(() -> locks.run(PROPOSAL, PAYMENTS, work));
      Thread other = Thread.ofPlatform().start(() -> locks.run(new ProposalId("other"), PAYMENTS, work));
      other.join(5000);
      boolean otherWaited = other.isAlive();
      boolean secondWaits = second.isAlive();
      release.countDown();
      first.join(5000);
      second.join(5000);

      assertFalse(otherWaited);
      assertTrue(secondWaits);
      assertEquals(1, most.get());
      assertEquals(0, locks.held());
   }

   private static void awaitQuietly(CountDownLatch latch) {
      try {
         latch.await(5, TimeUnit.SECONDS);
      } catch (InterruptedException interrupted) {
         Thread.currentThread().interrupt();
      }
   }
}
