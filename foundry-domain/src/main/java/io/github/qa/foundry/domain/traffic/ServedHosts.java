package io.github.qa.foundry.domain.traffic;

import java.util.Collection;
import java.util.Map;
import java.util.Set;
import java.util.stream.Collectors;

/**
 * What the contracts of a team space say of the traffic a recording may give:
 * the hosts they are served at, the scope of an imported recording, a call to
 * any other host ignored, and, for each host, the query parameters that carry a
 * credential, those the contracts served at that host declare included (E2.17,
 * §11 Données). A name one contract declares is no credential at a host it is
 * not served at.
 */
public record ServedHosts(Set<HostName> hosts, Map<HostName, CredentialQuery> declared) {
   public ServedHosts {
      hosts = Set.copyOf(hosts);
      declared = Map.copyOf(declared);
   }

   /** The hosts of these names, a blank one left out. */
   public static ServedHosts named(Collection<String> names) {
      return named(names, Map.of());
   }

   /**
    * The hosts of these names, a blank one left out, and the query parameters the
    * contracts served at each host declare as API keys.
    */
   public static ServedHosts named(Collection<String> names, Map<String, ? extends Collection<String>> queryKeys) {
      return new ServedHosts(
            names.stream().filter(name -> !name.isBlank()).map(HostName::new).collect(Collectors.toSet()),
            queryKeys.entrySet().stream().filter(keys -> !keys.getKey().isBlank())
                  .collect(Collectors.toMap(keys -> new HostName(keys.getKey()),
                        keys -> CredentialQuery.standard().declaring(keys.getValue()),
                        (one, other) -> one.declaring(other.names()))));
   }

   public boolean serves(HostName host) {
      return hosts.contains(host);
   }

   /** The query parameters that carry a credential in a call to that host. */
   public CredentialQuery credentialsAt(HostName host) {
      return declared.getOrDefault(host, CredentialQuery.standard());
   }
}
