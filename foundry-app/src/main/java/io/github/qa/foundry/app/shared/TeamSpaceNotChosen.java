package io.github.qa.foundry.app.shared;

/**
 * Refusal of a request that names no team space while the caller belongs to
 * none or to several.
 */
public final class TeamSpaceNotChosen extends RuntimeException {
   public TeamSpaceNotChosen() {
      super("TeamSpaceNotChosen");
   }
}
