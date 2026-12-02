package io.github.qa.foundry.domain.shared;

import java.util.regex.Pattern;

/**
 * The team space everything belongs to (§11 Isolation). Shared kernel. A slug:
 * lower-case letters, digits and {@code -}, starting with a letter or a digit
 * ({@code payments-team}), so that it names one team folder and no other.
 */
public record TeamSpaceId(String value) {
   private static final Pattern SLUG = Pattern.compile("[a-z0-9][a-z0-9-]*");

   public TeamSpaceId {
      if (!isTeamSpace(value)) {
         throw new IllegalArgumentException("Not a team space: " + value);
      }
   }

   /** Whether this text names a team space. */
   public static boolean isTeamSpace(String text) {
      return text != null && SLUG.matcher(text).matches();
   }
}
