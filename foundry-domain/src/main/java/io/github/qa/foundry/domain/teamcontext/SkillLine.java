package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.CredentialName;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * One line of what a skill says (E4.1, §11 Données), read for a value given to
 * a name: {@code apiKey: sk-…}, {@code - token = x}, {@code "password": "…"},
 * {@code **apiKey**: sk-…}, {@code API key: sk-…},
 * {@code export GITHUB_TOKEN=ghp_…}, or a table row {@code | token | abc |}.
 * The value is on the same line. Untrusted text: only the {@value #LONGEST_KEY}
 * characters before the first {@code :} or {@code =} are matched, by patterns
 * that never backtrack, so a line of any length reads in linear time.
 */
record SkillLine(String text) {
   static final int LONGEST_KEY = 128;
   private static final Pattern DECORATION = Pattern.compile("[ \\t]*+(?:[-*+>][ \\t]*+)*+(?:export[ \\t]++)?+");
   private static final Pattern KEY = Pattern
         .compile("[*\"'`]*+([A-Za-z0-9_.-]++(?:[ \\t]++[A-Za-z0-9_.-]++){0,2}+)[*\"'`]*+[ \\t]*+");
   private static final Pattern TABLE_ROW = Pattern.compile("[ \\t]*+\\|");
   private static final Pattern CELL = Pattern.compile("\\|");
   private static final int KEY_CELL = 1;
   private static final int VALUE_CELL = 2;

   /** Whether this line gives a value to a credential name. */
   boolean givesACredential() {
      return keyed().or(this::tabled).filter(key -> new CredentialName(key).isCredential()).isPresent();
   }

   /** The name a {@code :} or {@code =} gives a value to on this line. */
   private Optional<String> keyed() {
      int sign = sign();
      return Optional.of(sign).filter(found -> found >= 0 && found <= LONGEST_KEY)
            .filter(found -> !text.substring(found + 1).isBlank()).flatMap(found -> key(text.substring(0, found)));
   }

   private int sign() {
      int colon = text.indexOf(':');
      int equals = text.indexOf('=');
      return colon < 0 || equals >= 0 && equals < colon ? equals : colon;
   }

   private static Optional<String> key(String before) {
      Matcher decoration = DECORATION.matcher(before);
      decoration.lookingAt();
      Matcher key = KEY.matcher(before).region(decoration.end(), before.length());
      return Optional.of(key).filter(Matcher::matches).map(matched -> matched.group(1));
   }

   /**
    * The name in the first cell of a table row whose second cell holds a value.
    */
   private Optional<String> tabled() {
      return Optional.of(text).filter(row -> TABLE_ROW.matcher(row).lookingAt())
            .map(row -> Arrays.asList(CELL.split(row, VALUE_CELL + 2))).filter(cells -> cells.size() > VALUE_CELL)
            .filter(cells -> !cells.get(VALUE_CELL).isBlank()).map(SkillLine::keyCell);
   }

   private static String keyCell(List<String> cells) {
      String key = cells.get(KEY_CELL).strip();
      return key.substring(0, Math.min(key.length(), LONGEST_KEY));
   }
}
