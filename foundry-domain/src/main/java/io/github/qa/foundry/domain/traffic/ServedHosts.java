package io.github.qa.foundry.domain.traffic;

import java.util.Collection;
import java.util.Set;
import java.util.stream.Collectors;

/**
 * The hosts the contracts of a team space are served at: the scope of an
 * imported recording, a call to any other host ignored (E2.17).
 */
public record ServedHosts(Set<HostName> hosts) {
   public ServedHosts {
      hosts = Set.copyOf(hosts);
   }

   /** The hosts of these names, a blank one left out. */
   public static ServedHosts named(Collection<String> names) {
      return new ServedHosts(
            names.stream().filter(name -> !name.isBlank()).map(HostName::new).collect(Collectors.toSet()));
   }

   public boolean serves(HostName host) {
      return hosts.contains(host);
   }
}
