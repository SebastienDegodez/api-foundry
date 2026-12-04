package io.github.qa.foundry.domain.teamcontext;

import java.util.Optional;
import java.util.regex.Pattern;

/**
 * A value a team learned (E4.2), as text: {@code CUS-20931}. Learned from what
 * a person wrote in place of a proposed value: a JSON string without its
 * quotes, a number or a boolean as written, a text that is not JSON as typed;
 * never an object, an array or {@code null}. At most {@value #LONGEST}
 * characters without control character nor line or paragraph separator. Never a
 * value its sender masked ({@code ***}, {@code xxxx}, {@code REDACTED},
 * {@code [masked]}) nor one shaped as a key or token ({@code ghp_…},
 * {@code AKIA…}, a JSON web token): such a value is never learned, so it never
 * reaches a repository (§11 Données).
 */
public record MemoryValue(String text) {
   static final int LONGEST = 128;
   private static final Pattern STRUCTURE = Pattern.compile("\\s*(?:[\\[{].*|null\\s*)", Pattern.DOTALL);
   private static final Pattern QUOTED = Pattern.compile("\"((?:[^\"\\\\]|\\\\[\"\\\\/])*)\"");
   private static final Pattern ESCAPED = Pattern.compile("\\\\([\"\\\\/])");
   private static final Pattern CONTROL = Pattern.compile("[\\p{Cc}\\p{Zl}\\p{Zp}]");
   private static final Pattern MASKED = Pattern.compile(
         "(?=.*[*•#])[*•xX#]{3,}|[xX]{4,}|[\\[<({]?(?:redacted|masked|hidden|removed|filtered)[\\]>)}]?",
         Pattern.CASE_INSENSITIVE);
   private static final Pattern SECRET = Pattern.compile("-----BEGIN [A-Z ]*PRIVATE KEY-----"
         + "|\\bgh[pousr]_[A-Za-z0-9]{36,}|\\bgithub_pat_[A-Za-z0-9_]{22,}|\\b(?:AKIA|ASIA)[0-9A-Z]{16}\\b"
         + "|\\bxox[abposr]-[A-Za-z0-9-]{10,}|\\b[rs]k_live_[0-9A-Za-z]{16,}|\\bAIza[0-9A-Za-z_-]{35}"
         + "|\\beyJ[A-Za-z0-9_-]{8,}\\.eyJ[A-Za-z0-9_-]{8,}\\.[A-Za-z0-9_-]{8,}");
   private static final Pattern PLAIN = Pattern.compile(
         "(?!(?i:y|n|yes|no|true|false|on|off|null)$)[A-Za-z][A-Za-z0-9._@+/-]*|-?(?:0|[1-9][0-9]*)(?:\\.[0-9]+)?");

   public MemoryValue {
      if (!fits(text)) {
         throw new IllegalArgumentException("A memory value has 1 to " + LONGEST + " characters, none a control one");
      }
   }

   /** The value of this text; none for a text out of bounds. */
   public static Optional<MemoryValue> named(String text) {
      return Optional.ofNullable(text).filter(MemoryValue::fits).map(MemoryValue::new);
   }

   /**
    * The value a correction written as this JSON text teaches; none for a
    * structure, {@code null}, a text out of bounds, a masked or a secret value.
    */
   public static Optional<MemoryValue> corrected(String json) {
      return Optional.ofNullable(json).filter(written -> !STRUCTURE.matcher(written).matches())
            .map(MemoryValue::unquoted).flatMap(MemoryValue::named).filter(MemoryValue::isSafe);
   }

   /**
    * Whether it may leave Foundry: neither masked nor shaped as a key or token.
    */
   public boolean isSafe() {
      return !MASKED.matcher(text).matches() && !SECRET.matcher(text).find();
   }

   /**
    * The value as one YAML list item: plain when YAML reads it back as the same
    * text, else between double quotes.
    */
   public String yamlItem() {
      if (PLAIN.matcher(text).matches()) {
         return text;
      }
      return "\"" + text.replace("\\", "\\\\").replace("\"", "\\\"") + "\"";
   }

   /**
    * A JSON string without its quotes and with its escaped quote, backslash or
    * slash; any other text as written, a string with another escape kept quoted
    * and so learned as typed.
    */
   private static String unquoted(String json) {
      return Optional.of(json).filter(written -> QUOTED.matcher(written).matches())
            .map(quoted -> ESCAPED.matcher(quoted.substring(1, quoted.length() - 1)).replaceAll("$1")).orElse(json);
   }

   private static boolean fits(String text) {
      return text != null && !text.isBlank() && text.length() <= LONGEST && !CONTROL.matcher(text).find();
   }
}
