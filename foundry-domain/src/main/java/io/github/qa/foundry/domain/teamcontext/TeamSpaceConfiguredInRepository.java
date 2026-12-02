package io.github.qa.foundry.domain.teamcontext;

/**
 * Refusal of a first launch for a team space whose {@code .foundry/config.yaml}
 * was written by hand in its repository (E5.6, §10): its configuration stays
 * the team's own.
 */
public final class TeamSpaceConfiguredInRepository extends RuntimeException {
   public TeamSpaceConfiguredInRepository() {
      super("TeamSpaceConfiguredInRepository");
   }
}
