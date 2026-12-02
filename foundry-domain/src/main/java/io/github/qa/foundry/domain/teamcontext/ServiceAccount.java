package io.github.qa.foundry.domain.teamcontext;

/**
 * The read-only service account Foundry reads Microcks with
 * ({@code foundry-reader}) (E5.6). Not blank, else
 * {@link MicrocksAddressInvalid}.
 */
public record ServiceAccount(String name) {
   public ServiceAccount {
      if (name == null || name.isBlank()) {
         throw new MicrocksAddressInvalid();
      }
   }
}
