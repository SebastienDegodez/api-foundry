package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.application.proposal.command.MergeAutomaticallyHandler;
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
 * Tries again, at a fixed interval of the instance
 * ({@code foundry.automatic-merge.interval}, two minutes by default; zero
 * switches it off), every automatic merge awaiting its forge (E4.3): one
 * thread, one merge at a time; a retry that fails is logged and the next one
 * comes.
 */
@ApplicationScoped
public class AutomaticMergeRetries {
   private static final System.Logger LOG = System.getLogger(AutomaticMergeRetries.class.getName());

   private final MergeAutomaticallyHandler mergeAutomatically;
   private final Duration interval;
   private Optional<ScheduledExecutorService> timer = Optional.empty();

   public AutomaticMergeRetries(MergeAutomaticallyHandler mergeAutomatically,
         @ConfigProperty(name = "foundry.automatic-merge.interval", defaultValue = "PT2M") Duration interval) {
      this.mergeAutomatically = mergeAutomatically;
      this.interval = interval;
   }

   void start(@Observes StartupEvent started) {
      if (interval.isZero() || interval.isNegative()) {
         return;
      }
      ScheduledExecutorService scheduled = Executors.newSingleThreadScheduledExecutor(Thread.ofVirtual().factory());
      scheduled.scheduleWithFixedDelay(this::retry, interval.toMillis(), interval.toMillis(), TimeUnit.MILLISECONDS);
      timer = Optional.of(scheduled);
   }

   void stop(@Observes ShutdownEvent stopped) {
      timer.ifPresent(ScheduledExecutorService::shutdownNow);
   }

   /** One round of retries, as the timer runs it. */
   public void retry() {
      try {
         mergeAutomatically.retryAwaiting();
      } catch (RuntimeException failed) {
         LOG.log(System.Logger.Level.WARNING, "A round of automatic merges failed: {0}",
               Printable.of(failed.getMessage()));
      }
   }
}
