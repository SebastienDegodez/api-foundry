package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.Arrays;
import java.util.Locale;
import java.util.stream.Collectors;

/**
 * The API's file-name stem: its name and version in lower case, words joined by
 * {@code -}; « API Pastry » 2.0 gives {@code api-pastry-2.0}.
 */
public record ApiSlug(String value) {
   private static final String WORD_SEPARATORS = "[^\\p{Alnum}.]+";

   public static ApiSlug of(ApiIdentity api) {
      String words = api.displayName().toLowerCase(Locale.ROOT);
      return new ApiSlug(Arrays.stream(words.split(WORD_SEPARATORS)).filter(word -> !word.isEmpty())
            .collect(Collectors.joining("-")));
   }
}
