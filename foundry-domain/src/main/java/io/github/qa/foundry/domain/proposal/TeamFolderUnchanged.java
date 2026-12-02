package io.github.qa.foundry.domain.proposal;

/**
 * Refusal of a team folder change that changes nothing (E5.3): names the file;
 * the entry point picks the message.
 */
public final class TeamFolderUnchanged extends RuntimeException {
   private final transient DocumentPath path;

   public TeamFolderUnchanged(DocumentPath path) {
      super("TeamFolderUnchanged");
      this.path = path;
   }

   public DocumentPath path() {
      return path;
   }
}
