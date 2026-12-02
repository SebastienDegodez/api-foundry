package io.github.qa.foundry.domain.teamcontext;

/**
 * Where a team space stands with its first launch (E5.6): at its first launch
 * (its folder holds no {@code .foundry/config.yaml}), set up by a first launch,
 * or configured by hand in its repository, which no first launch overwrites.
 */
public enum SetupState {
   FIRST_LAUNCH, SET_UP, CONFIGURED_IN_REPOSITORY;

   /** Whether the team space is still to be set up. */
   public boolean firstLaunch() {
      return this == FIRST_LAUNCH;
   }

   /**
    * Refuses, with {@link TeamSpaceConfiguredInRepository}, a first launch of a
    * team space configured in its repository.
    */
   public void requireSetupAllowed() {
      if (this == CONFIGURED_IN_REPOSITORY) {
         throw new TeamSpaceConfiguredInRepository();
      }
   }
}
