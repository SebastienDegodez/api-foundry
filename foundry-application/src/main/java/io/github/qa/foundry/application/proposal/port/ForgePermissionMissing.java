package io.github.qa.foundry.application.proposal.port;

/**
 * Refusal: Foundry's identity on the forge lacks a right the delivery needs,
 * named as the forge names it (the GitHub App's {@code contents:write}, Azure
 * DevOps' « Code (Read &amp; Write) »); nothing was written.
 */
public final class ForgePermissionMissing extends RuntimeException {
   private final String permission;

   public ForgePermissionMissing(String permission) {
      super("ForgePermissionMissing");
      this.permission = permission;
   }

   public String permission() {
      return permission;
   }
}
