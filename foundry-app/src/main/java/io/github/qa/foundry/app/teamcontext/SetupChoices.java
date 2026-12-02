package io.github.qa.foundry.app.teamcontext;

/**
 * The choices the first launch sends (E5.6): the GitHub repository and the
 * pattern of its contract files, the delivery ({@code pull-requests},
 * {@code zip}) and, when connected, Microcks; none when Microcks was skipped.
 */
public record SetupChoices(String repository, String contractFiles, String delivery, MicrocksChoice microcks) {
   static SetupChoices none() {
      return new SetupChoices(null, null, null, null);
   }

   /** The Microcks connected at the first launch: its URL and service account. */
   public record MicrocksChoice(String url, String serviceAccount) {
   }
}
