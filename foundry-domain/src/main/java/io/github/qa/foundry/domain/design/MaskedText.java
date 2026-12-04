package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.regex.Pattern;

/**
 * Whether an observed value is one its sender masked (E2.15): a JSON string
 * made only of {@code *}, {@code •}, {@code x}, {@code X} or {@code #}, at
 * least three of them with one that is not a letter, or at least four {@code x}
 * or {@code X} alone, so that a code such as {@code XXX} is not masked, or one
 * of the words {@code redacted}, {@code masked}, {@code hidden},
 * {@code removed}, {@code filtered}, in any case, in brackets or not. Traffic
 * is untrusted: only a JSON string of at most {@value #LONGEST} characters is
 * looked at, by a fixed expression of Foundry's own, never by a pattern of a
 * contract.
 */
final class MaskedText {
   static final int LONGEST = 64;
   private static final Pattern MASKED = Pattern.compile(
         "(?=.*[*•#])[*•xX#]{3,}|[xX]{4,}|[\\[<({]?(?:redacted|masked|hidden|removed|filtered)[\\]>)}]?",
         Pattern.CASE_INSENSITIVE);

   private MaskedText() {
   }

   static boolean masks(ExampleValue value) {
      return Optional.of(value).filter(json -> json.json().length() <= LONGEST + 2).filter(ExampleValue::isText)
            .map(ExampleValue::text).filter(text -> MASKED.matcher(text).matches()).isPresent();
   }
}
