package io.github.qa.foundry.application.traffic.api;

import io.github.qa.foundry.domain.traffic.CredentialQuery;
import java.util.Set;

/**
 * Published language of Traffic observation (§11 Données, E2.17): the names of
 * the query parameters that always carry a credential, lower case, as Traffic
 * observation reads them; no other context decides it again.
 */
public final class CredentialParameters {
   private CredentialParameters() {
   }

   public static Set<String> names() {
      return CredentialQuery.standard().names();
   }
}
