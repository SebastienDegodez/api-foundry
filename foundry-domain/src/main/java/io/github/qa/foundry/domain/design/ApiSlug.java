package io.github.qa.foundry.domain.design;

import java.util.Arrays;
import java.util.Locale;
import java.util.stream.Collectors;

/**
 * The API's file-name stem: its name and version in lower case, words joined by
 * {@code -}; « API Pastry » 2.0 gives {@code api-pastry-2.0}.
 */
public record ApiSlug(String value) {
   private static final String WORD_SEPARATORS = "[^\\p{Alnum}.]+";

   public static ApiSlug of(String apiName, String apiVersion) {
      String words = (apiName + " " + apiVersion).toLowerCase(Locale.ROOT);
      return new ApiSlug(Arrays.stream(words.split(WORD_SEPARATORS)).filter(word -> !word.isEmpty())
            .collect(Collectors.joining("-")));
   }
}
