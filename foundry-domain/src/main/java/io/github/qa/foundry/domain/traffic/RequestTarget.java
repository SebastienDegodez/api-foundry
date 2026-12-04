package io.github.qa.foundry.domain.traffic;

import java.util.Optional;
import java.util.stream.Stream;

/**
 * What an observed request names: its path ({@code /pastry/Millefeuille}) and
 * its query, if any ({@code size=S}), OpenTelemetry's {@code url.path} and
 * {@code url.query}.
 */
public record RequestTarget(String path, Optional<String> query) {
   /**
    * The names of the credential parameters its query carries unmasked (§11
    * Données, E2.17).
    */
   Stream<String> exposedCredentials(CredentialQuery credentials) {
      return credentials.exposed(query);
   }

   /** The same target without the credential parameters of its query. */
   RequestTarget withoutCredentials(CredentialQuery credentials) {
      return new RequestTarget(path, credentials.withoutCredentials(query));
   }
}
