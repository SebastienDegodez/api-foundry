package io.github.qa.foundry.app.shared;

/** Refusal of a request only an administrator of the instance may make. */
public final class NotAnAdministrator extends RuntimeException {
   public NotAnAdministrator() {
      super("NotAnAdministrator");
   }
}
