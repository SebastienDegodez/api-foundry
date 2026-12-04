package io.github.qa.foundry.domain.design;

import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.regex.Pattern;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * The name of a path parameter ({@code orderId}): a letter or {@code _} first,
 * then letters, digits, {@code _}, {@code -} or {@code .}; refused with
 * {@link PathPatternInvalid} otherwise (E2.8).
 */
public record ParameterName(String value) {
   private static final Pattern VALID = Pattern.compile("[\\p{L}_][\\p{L}\\p{Nd}_.-]*");
   private static final Pattern GENERIC = Pattern.compile("(param|parameter|arg|argument|var|variable|p)\\p{Nd}*",
         Pattern.CASE_INSENSITIVE);
   private static final Pattern WORD_BREAKS = Pattern.compile("[^\\p{L}\\p{Nd}]+");
   private static final String IDENTIFIER_SUFFIX = "Id";
   static final ParameterName IDENTIFIER = new ParameterName("id");

   public ParameterName {
      if (!valid(value)) {
         throw new PathPatternInvalid(value);
      }
   }

   static boolean valid(String value) {
      return VALID.matcher(value).matches();
   }

   /**
    * The name of the parameter after the word before it: its last word singular,
    * the words in lower camel case, {@code Id} appended ({@code order-lines} →
    * {@code orderLineId}); {@code id} when the word holds no letter.
    */
   static ParameterName after(PathSegment word) {
      List<String> words = Arrays.stream(WORD_BREAKS.split(word.decoded())).filter(part -> !part.isEmpty())
            .map(part -> part.toLowerCase(Locale.ROOT)).toList();
      return Optional.of(words).filter(found -> !found.isEmpty())
            .map(found -> new ParameterName(camelCase(found) + IDENTIFIER_SUFFIX)).orElse(IDENTIFIER);
   }

   private static String camelCase(List<String> words) {
      List<String> singular = Stream
            .concat(words.stream().limit(words.size() - 1L), Stream.of(PluralEnding.singularOf(words.getLast())))
            .toList();
      return singular.getFirst()
            + singular.stream().skip(1).map(ParameterName::capitalized).collect(Collectors.joining());
   }

   private static String capitalized(String word) {
      return word.substring(0, 1).toUpperCase(Locale.ROOT) + word.substring(1);
   }

   /**
    * Whether the name says nothing of what it holds: {@code param},
    * {@code param1}, {@code arg2}, {@code p3}… (E2.8).
    */
   boolean generic() {
      return GENERIC.matcher(value).matches();
   }

   /**
    * This name followed by its rank in a pattern that already uses it
    * ({@code cartId2}).
    */
   ParameterName ranked(int rank) {
      return new ParameterName(value + rank);
   }
}
