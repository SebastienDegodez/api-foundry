package io.github.qa.foundry.domain.traffic;

import java.net.URLDecoder;
import java.nio.charset.StandardCharsets;
import java.util.Arrays;
import java.util.Locale;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * The query parameters that carry a credential (§11 Données, E2.17), by their
 * name without case: {@code access_token}, {@code api_key}, {@code apikey},
 * {@code token}, {@code key}, {@code code}, {@code sig}, {@code signature},
 * {@code X-Amz-Signature}, {@code X-Amz-Credential},
 * {@code X-Amz-Security-Token}. A recording refuses one whose value, decoded,
 * is not masked as a credential header's is, and keeps none of them.
 */
final class CredentialQuery {
   private static final Set<String> NAMES = Set.of("access_token", "api_key", "apikey", "token", "key", "code", "sig",
         "signature", "x-amz-signature", "x-amz-credential", "x-amz-security-token");
   private static final String AND = "&";

   private CredentialQuery() {
   }

   /**
    * The names of the credential parameters of the query whose value is not
    * masked.
    */
   static Stream<String> exposed(Optional<String> query) {
      return parameters(query).filter(CredentialQuery::carries)
            .filter(parameter -> !CredentialHeader.masked(decoded(value(parameter)))).map(CredentialQuery::name);
   }

   /**
    * The same query without its credential parameters; none when nothing is left.
    */
   static Optional<String> withoutCredentials(Optional<String> query) {
      return query
            .map(text -> parameters(query).filter(parameter -> !carries(parameter)).collect(Collectors.joining(AND)))
            .filter(kept -> !kept.isEmpty());
   }

   private static Stream<String> parameters(Optional<String> query) {
      return query.stream().flatMap(text -> Arrays.stream(text.split(AND))).filter(parameter -> !parameter.isEmpty());
   }

   private static boolean carries(String parameter) {
      return NAMES.contains(name(parameter));
   }

   private static String name(String parameter) {
      return decoded(parameter.split("=", 2)[0]).strip().toLowerCase(Locale.ROOT);
   }

   private static String value(String parameter) {
      String[] parts = parameter.split("=", 2);
      return parts.length > 1 ? parts[1] : "";
   }

   /** Percent-decoded, leniently: a bad escape keeps the text as written. */
   private static String decoded(String text) {
      try {
         return URLDecoder.decode(text, StandardCharsets.UTF_8);
      } catch (IllegalArgumentException badEscape) {
         return text;
      }
   }
}
