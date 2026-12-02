package io.github.qa.foundry.domain.teamcontext;

/**
 * Refusal of a Microcks connection without an absolute {@code http} or
 * {@code https} URL, or without a service account (E5.6); the entry point picks
 * the message.
 */
public final class MicrocksAddressInvalid extends RuntimeException {
   public MicrocksAddressInvalid() {
      super("MicrocksAddressInvalid");
   }
}
