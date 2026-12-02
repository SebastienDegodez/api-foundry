package io.github.qa.foundry.domain.teamcontext;

import java.net.URI;
import java.util.Set;

/**
 * The Microcks a team space connects at its first launch (E5.6): its absolute
 * {@code http} or {@code https} address and the service account Foundry reads
 * it with; refused with {@link MicrocksAddressInvalid} otherwise.
 */
public record MicrocksLink(URI address, ServiceAccount account) {
   private static final Set<String> SCHEMES = Set.of("http", "https");

   public MicrocksLink {
      if (address == null || !SCHEMES.contains(String.valueOf(address.getScheme())) || address.getHost() == null) {
         throw new MicrocksAddressInvalid();
      }
   }

   /** The link of this URL and service account, as a person writes them. */
   public static MicrocksLink of(String address, String account) {
      return new MicrocksLink(parsed(address), new ServiceAccount(account));
   }

   private static URI parsed(String address) {
      try {
         return URI.create(String.valueOf(address));
      } catch (IllegalArgumentException notAnAddress) {
         throw new MicrocksAddressInvalid();
      }
   }
}
