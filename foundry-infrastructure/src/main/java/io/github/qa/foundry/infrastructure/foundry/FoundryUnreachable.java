package io.github.qa.foundry.infrastructure.foundry;

/**
 * The Foundry instance did not answer within the timeout, or could not be
 * reached at its address. Never carries the token.
 */
public final class FoundryUnreachable extends RuntimeException {
   FoundryUnreachable(String address, Throwable cause) {
      super(address, cause);
   }

   /** The address of the instance that did not answer. */
   public String address() {
      return getMessage();
   }
}
