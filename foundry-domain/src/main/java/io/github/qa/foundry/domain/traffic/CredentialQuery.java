package io.github.qa.foundry.domain.traffic;

import java.net.URLDecoder;
import java.nio.charset.StandardCharsets;
import java.util.Arrays;
import java.util.Collection;
import java.util.Locale;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * The query parameters that carry a credential (§11 Données, E2.17), by their
 * name without case, once percent-decoded: the names that are always one,
 * {@code access_token}, {@code api_key}, {@code apikey},
 * {@code X-Amz-Signature}, {@code X-Amz-Credential} and
 * {@code X-Amz-Security-Token}, and those the contracts of the team space
 * declare as an {@code apiKey} security scheme {@code in: query}. A name as
 * common as {@code code}, {@code key} or {@code token} is not one unless a
 * contract declares it, so that an ordinary query does not refuse a file
 * browsers never mask. A recording refuses a credential parameter whose value,
 * decoded, is not masked as a credential header's is, and keeps none of them.
 */
public record CredentialQuery(Set<String> names) {
   private static final Set<String> ALWAYS = Set.of("access_token", "api_key", "apikey", "x-amz-signature",
         "x-amz-credential", "x-amz-security-token");
   private static final String AND = "&";

   public CredentialQuery {
      names = names.stream().map(name -> name.strip().toLowerCase(Locale.ROOT)).filter(name -> !name.isEmpty())
            .collect(Collectors.toUnmodifiableSet());
   }

   /** The names that are always a credential. */
   public static CredentialQuery standard() {
      return new CredentialQuery(ALWAYS);
   }

   /** These names too, as the contracts declare them. */
   public CredentialQuery declaring(Collection<String> declared) {
      return new CredentialQuery(Stream.concat(names.stream(), declared.stream()).collect(Collectors.toSet()));
   }

   /**
    * The names of the credential parameters of the query whose value is not
    * masked.
    */
   Stream<String> exposed(Optional<String> query) {
      return parameters(query).filter(this::carries)
            .filter(parameter -> !CredentialHeader.masked(decoded(value(parameter)))).map(CredentialQuery::name);
   }

   /**
    * The same query without its credential parameters; none when nothing is left.
    */
   Optional<String> withoutCredentials(Optional<String> query) {
      return query
            .map(text -> parameters(query).filter(parameter -> !carries(parameter)).collect(Collectors.joining(AND)))
            .filter(kept -> !kept.isEmpty());
   }

   private static Stream<String> parameters(Optional<String> query) {
      return query.stream().flatMap(text -> Arrays.stream(text.split(AND))).filter(parameter -> !parameter.isEmpty());
   }

   private boolean carries(String parameter) {
      return names.contains(name(parameter));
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
