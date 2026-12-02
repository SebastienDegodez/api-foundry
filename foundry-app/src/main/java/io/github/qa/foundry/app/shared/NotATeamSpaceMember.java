package io.github.qa.foundry.app.shared;

/** Refusal of a request for a team space the caller does not belong to. */
public final class NotATeamSpaceMember extends RuntimeException {
   private final String teamSpace;

   public NotATeamSpaceMember(String teamSpace) {
      super("NotATeamSpaceMember");
      this.teamSpace = teamSpace;
   }

   public String teamSpace() {
      return teamSpace;
   }
}
