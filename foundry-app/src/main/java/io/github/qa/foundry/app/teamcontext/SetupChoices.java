package io.github.qa.foundry.app.teamcontext;

import io.github.qa.foundry.domain.shared.Forge;

/**
 * The choices the first launch sends (E5.6): the forge ({@code github} when
 * absent, {@code azure-devops}), the repository and the pattern of its contract
 * files, the delivery ({@code pull-requests}, {@code zip}) and, when connected,
 * Microcks; none when Microcks was skipped.
 */
public record SetupChoices(String forge, String repository, String contractFiles, String delivery,
      MicrocksChoice microcks) {
   static SetupChoices none() {
      return new SetupChoices(null, null, null, null, null);
   }

   /** The forge chosen, GitHub when none is. */
   Forge chosenForge() {
      return forgeNamed(forge);
   }

   static Forge forgeNamed(String forge) {
      return forge == null || forge.isBlank() ? Forge.GITHUB : Forge.named(forge);
   }

   /** The Microcks connected at the first launch: its URL and service account. */
   public record MicrocksChoice(String url, String serviceAccount) {
   }
}
