package io.github.qa.foundry.application.traffic.command;

/**
 * An export without a team token, or whose token designates no team space:
 * nothing of it is read nor kept (E2.7, §11 Isolation).
 */
public final class TrafficTokenRefused extends RuntimeException {
   public TrafficTokenRefused() {
      super("No team space has this token");
   }
}
