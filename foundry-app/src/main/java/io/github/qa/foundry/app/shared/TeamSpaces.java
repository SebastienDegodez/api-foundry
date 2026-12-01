package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * The team space of every request until team spaces exist (story #32).
 */
public final class TeamSpaces {
   public static final TeamSpaceId DEFAULT = new TeamSpaceId("default");

   private TeamSpaces() {
   }
}
