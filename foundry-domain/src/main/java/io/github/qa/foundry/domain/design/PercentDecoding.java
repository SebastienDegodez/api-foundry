package io.github.qa.foundry.domain.design;

import java.nio.ByteBuffer;
import java.nio.charset.CharacterCodingException;
import java.nio.charset.CodingErrorAction;
import java.nio.charset.StandardCharsets;
import java.util.HexFormat;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * The percent-decoding of what a call observed (E2.3), lenient: observed
 * traffic is what it is, so a sequence that is not a valid escape ({@code %zz},
 * a trailing {@code %}, {@code 50%}) or that does not decode as UTF-8 is kept
 * as written, never refused. In a path {@code +} is itself; in a query it is a
 * space, as forms send it ({@code %2B} stays a plus).
 */
final class PercentDecoding {
   private static final Pattern ESCAPES = Pattern.compile("(?:%[0-9A-Fa-f]{2})+");

   private PercentDecoding() {
   }

   /**
    * A path segment: {@code Tarte%20aux%20pommes} reads {@code Tarte aux pommes}.
    */
   static String segment(String text) {
      return decoded(text);
   }

   /** A query name or value: {@code size=S+M} reads {@code S M}. */
   static String query(String text) {
      return decoded(text.replace('+', ' '));
   }

   private static String decoded(String text) {
      return ESCAPES.matcher(text).replaceAll(escapes -> Matcher.quoteReplacement(utf8(escapes.group())));
   }

   private static String utf8(String escapes) {
      byte[] bytes = HexFormat.of().parseHex(escapes.replace("%", ""));
      try {
         return StandardCharsets.UTF_8.newDecoder().onMalformedInput(CodingErrorAction.REPORT)
               .onUnmappableCharacter(CodingErrorAction.REPORT).decode(ByteBuffer.wrap(bytes)).toString();
      } catch (CharacterCodingException notUtf8) {
         return escapes;
      }
   }
}
