package io.github.qa.foundry.application.traffic.command;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Duration;

/**
 * Refusal: the team space switched its reception off (E2.5). Its payload is not
 * parsed and nothing of it is kept. Its {@link #retryAfter()}, an hour, is past
 * the five minutes a Collector retries by default, so that it drops the export
 * rather than resend it.
 */
public final class TrafficReceptionSwitchedOff extends RuntimeException {
   private static final Duration RETRY_AFTER = Duration.ofHours(1);
   private final transient TeamSpaceId teamSpaceId;

   public TrafficReceptionSwitchedOff(TeamSpaceId teamSpaceId) {
      super("The reception of " + teamSpaceId.value() + " is switched off", null, false, false);
      this.teamSpaceId = teamSpaceId;
   }

   public TeamSpaceId teamSpaceId() {
      return teamSpaceId;
   }

   /** How long the sender waits before it retries. */
   public Duration retryAfter() {
      return RETRY_AFTER;
   }
}
