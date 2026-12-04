package io.github.qa.foundry.domain.traffic;

import java.util.stream.Stream;

/**
 * One entry of a recording read as an HTTP call: the host it reached and its
 * exchange, of the same model as a span gives (E2.17, E2.2).
 */
public record RecordedCall(HostName host, Exchange exchange) {
   Stream<String> exposedCredentials() {
      return exchange.exposedCredentials();
   }

   Stream<String> exposedQueryCredentials(CredentialQuery credentials) {
      return exchange.exposedQueryCredentials(credentials);
   }

   boolean within(ServedHosts hosts) {
      return hosts.serves(host);
   }
}
