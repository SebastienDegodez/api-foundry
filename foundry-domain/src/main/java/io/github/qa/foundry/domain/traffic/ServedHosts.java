package io.github.qa.foundry.domain.traffic;

import java.util.Collection;
import java.util.List;
import java.util.Set;
import java.util.stream.Collectors;

/**
 * What the contracts of a team space say of the traffic a recording may give:
 * the hosts they are served at, the scope of an imported recording, a call to
 * any other host ignored, and the query parameters that carry a credential,
 * those they declare included (E2.17, §11 Données).
 */
public record ServedHosts(Set<HostName> hosts, CredentialQuery credentials) {
   public ServedHosts {
      hosts = Set.copyOf(hosts);
   }

   /** The hosts of these names, a blank one left out. */
   public static ServedHosts named(Collection<String> names) {
      return named(names, List.of());
   }

   /**
    * The hosts of these names, a blank one left out, and the query parameters the
    * contracts declare as API keys.
    */
   public static ServedHosts named(Collection<String> names, Collection<String> queryKeys) {
      return new ServedHosts(
            names.stream().filter(name -> !name.isBlank()).map(HostName::new).collect(Collectors.toSet()),
            CredentialQuery.standard().declaring(queryKeys));
   }

   public boolean serves(HostName host) {
      return hosts.contains(host);
   }
}
