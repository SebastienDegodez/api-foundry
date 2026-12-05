package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.application.proposal.command.ForgetExpiredProposals;
import io.github.qa.foundry.application.proposal.command.ForgetExpiredProposalsHandler;
import io.github.qa.foundry.application.proposal.command.Printable;
import io.quarkus.runtime.ShutdownEvent;
import io.quarkus.runtime.StartupEvent;
import jakarta.enterprise.context.ApplicationScoped;
import jakarta.enterprise.event.Observes;
import java.time.Duration;
import java.util.Optional;
import java.util.concurrent.Executors;
import java.util.concurrent.ScheduledExecutorService;
import java.util.concurrent.TimeUnit;
import org.eclipse.microprofile.config.inject.ConfigProperty;

/**
 * Forgets, at a fixed interval of the instance
 * ({@code foundry.proposals.purge-interval}, ten minutes by default; zero
 * switches it off), the proposals older than their team space's retention
 * (EP-008-S06 AC-03, H3): one thread; a round that fails is logged and the next
 * one comes. Every replica runs it; forgetting a forgotten proposal does
 * nothing.
 */
@ApplicationScoped
public class ExpiredProposalsPurge {
   private static final System.Logger LOG = System.getLogger(ExpiredProposalsPurge.class.getName());

   private final ForgetExpiredProposalsHandler forgetExpiredProposals;
   private final Duration interval;
   private Optional<ScheduledExecutorService> timer = Optional.empty();

   public ExpiredProposalsPurge(ForgetExpiredProposalsHandler forgetExpiredProposals,
         @ConfigProperty(name = "foundry.proposals.purge-interval", defaultValue = "PT10M") Duration interval) {
      this.forgetExpiredProposals = forgetExpiredProposals;
      this.interval = interval;
   }

   void start(@Observes StartupEvent started) {
      if (interval.isZero() || interval.isNegative()) {
         return;
      }
      ScheduledExecutorService scheduled = Executors.newSingleThreadScheduledExecutor(Thread.ofVirtual().factory());
      scheduled.scheduleWithFixedDelay(this::purge, interval.toMillis(), interval.toMillis(), TimeUnit.MILLISECONDS);
      timer = Optional.of(scheduled);
   }

   void stop(@Observes ShutdownEvent stopped) {
      timer.ifPresent(ScheduledExecutorService::shutdownNow);
   }

   /** One round of the purge, as the timer runs it. */
   public void purge() {
      try {
         forgetExpiredProposals.handle(new ForgetExpiredProposals());
      } catch (RuntimeException failed) {
         LOG.log(System.Logger.Level.WARNING, "A round of the proposal purge failed: {0}",
               Printable.of(failed.getMessage()));
      }
   }
}
