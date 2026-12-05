package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.application.design.command.AiRegeneration;

/**
 * The form field {@code regenerateAi} of a generation (E1.7): {@code true} asks
 * the AI again for every gap; absent or {@code false}, the AI outputs already
 * written are taken again.
 */
final class AiRegenerationForm {
   private AiRegenerationForm() {
   }

   static AiRegeneration of(boolean regenerateAi) {
      return regenerateAi ? AiRegeneration.REQUESTED : AiRegeneration.NOT_REQUESTED;
   }
}
