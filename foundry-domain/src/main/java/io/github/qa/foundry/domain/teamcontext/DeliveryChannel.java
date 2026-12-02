package io.github.qa.foundry.domain.teamcontext;

/**
 * How the examples of a team space leave Foundry (E5.6, E1.5): pull requests on
 * GitHub, or a ZIP downloaded and imported by hand.
 */
public enum DeliveryChannel {
   PULL_REQUESTS, ZIP;

   /** The channel of this name ({@code pull-requests}, {@code zip}). */
   public static DeliveryChannel named(String text) {
      return ZIP;
   }

   /** Its name in settings and requests. */
   public String identifier() {
      return "";
   }

   /** Whether this channel needs the Foundry GitHub App installed. */
   public boolean requiresGitHubApp() {
      return false;
   }
}
