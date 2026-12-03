package io.github.qa.foundry.application.traffic.command;

import java.time.Duration;

/**
 * Refusal: the queue between reception and keeping does not admit the export
 * (E2.1, §11 Scalabilité). Nothing of it is kept; the sender retries after
 * {@link #retryAfter()}, and the same export is received whole once the queue
 * is emptied.
 */
public final class TrafficQueueFull extends RuntimeException {
   private static final Duration RETRY_AFTER = Duration.ofSeconds(1);

   public TrafficQueueFull() {
      super("The reception queue is full: retry", null, false, false);
   }

   /** How long the sender waits before it retries. */
   public Duration retryAfter() {
      return RETRY_AFTER;
   }
}
