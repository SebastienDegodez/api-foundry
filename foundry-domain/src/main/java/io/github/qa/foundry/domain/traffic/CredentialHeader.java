package io.github.qa.foundry.domain.traffic;

import java.util.Set;
import java.util.regex.Pattern;

/**
 * The headers that carry a credential, and when their value is masked (§11
 * Données, E2.17): a recording keeps none of them, and refuses one whose value
 * its author did not mask. A value is masked when it is empty or, after an
 * optional scheme ({@code Bearer }), made only of {@code *}, {@code •},
 * {@code x}, {@code X}, {@code #} or {@code .}, or one of the words
 * {@code redacted}, {@code masked}, {@code hidden}, {@code removed},
 * {@code filtered}, in brackets or not.
 */
final class CredentialHeader {
   private static final Set<String> NAMES = Set.of("authorization", "proxy-authorization", "cookie", "set-cookie",
         "x-api-key", "x-auth-token", "x-foundry-token");
   private static final Pattern MASKED = Pattern.compile(
         "(?:\\S+(?:\\s+|$))?(?:[*•xX#.]*|[\\[<({]?(?:redacted|masked|hidden|removed|filtered)[\\]>)}]?)",
         Pattern.CASE_INSENSITIVE);

   private CredentialHeader() {
   }

   /** Whether a header of that lower-case name carries a credential. */
   static boolean carries(String name) {
      return NAMES.contains(name);
   }

   /** Whether that header carries a credential its author did not mask. */
   static boolean exposes(String name, String value) {
      return carries(name) && !MASKED.matcher(value.strip()).matches();
   }
}
