package io.github.qa.foundry.domain.teamcontext;

import java.util.Arrays;

/**
 * How the examples of a team space leave Foundry (E5.6, E1.5): pull requests on
 * GitHub, which need the Foundry GitHub App installed, or a ZIP downloaded and
 * imported by hand, which needs nothing.
 */
public enum DeliveryChannel {
   PULL_REQUESTS("pull-requests", true), ZIP("zip", false);

   private final String identifier;
   private final boolean gitHubApp;

   DeliveryChannel(String identifier, boolean gitHubApp) {
      this.identifier = identifier;
      this.gitHubApp = gitHubApp;
   }

   /**
    * The channel of this name ({@code pull-requests}, {@code zip}); refused with
    * {@link DeliveryChannelNotSupported} otherwise.
    */
   public static DeliveryChannel named(String text) {
      return Arrays.stream(values()).filter(channel -> channel.identifier.equals(text)).findFirst()
            .orElseThrow(() -> new DeliveryChannelNotSupported(String.valueOf(text)));
   }

   /** Its name in settings and requests. */
   public String identifier() {
      return identifier;
   }

   /** Whether this channel needs the Foundry GitHub App installed. */
   public boolean requiresGitHubApp() {
      return gitHubApp;
   }
}
