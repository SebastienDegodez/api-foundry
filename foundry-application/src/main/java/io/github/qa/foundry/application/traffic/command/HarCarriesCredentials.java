package io.github.qa.foundry.application.traffic.command;

import java.util.List;

/**
 * A HAR file carrying a credential its author did not mask (§11 Données,
 * E2.17): refused whole, nothing of it kept; names the headers and the query
 * parameters to mask, never their values.
 */
public final class HarCarriesCredentials extends RuntimeException {
   private final List<String> headers;
   private final List<String> queryParameters;

   public HarCarriesCredentials(List<String> headers, List<String> queryParameters) {
      super("Credentials to mask: headers " + headers + ", query parameters " + queryParameters, null, false, false);
      this.headers = List.copyOf(headers);
      this.queryParameters = List.copyOf(queryParameters);
   }

   public List<String> headers() {
      return headers;
   }

   public List<String> queryParameters() {
      return queryParameters;
   }
}
