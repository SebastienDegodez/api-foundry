package io.github.qa.foundry.application.proposal.port;

/**
 * Refusal: the forge's App lacks a permission the delivery needs, named as the
 * forge names it ({@code contents:write}); nothing was written.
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
