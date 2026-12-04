package io.github.qa.foundry.domain.teamcontext;

import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * The text of a team's {@code .foundry/config.yaml} (PRD §10), as written. It
 * reads its confidence threshold, the top-level key
 * {@code confidenceThreshold}, whether the team allows automatic acceptance,
 * {@code autoAccept: true}, and revises the threshold by replacing only the
 * value on that line, or by adding that line at its end when the key is absent:
 * every other line stays byte for byte (E5.3).
 */
public record ConfigurationText(String value) {
   private static final String KEY = "confidenceThreshold: ";
   private static final Pattern AUTOMATIC_ACCEPTANCE = Pattern.compile("^autoAccept:[ \\t]*true[ \\t]*(?:#.*)?$",
         Pattern.MULTILINE);
   private static final Pattern THRESHOLD = Pattern
         .compile("^(confidenceThreshold:[ \\t]*)(\"[^\"\\r\\n]*\"|'[^'\\r\\n]*'|[^\\s#]*)", Pattern.MULTILINE);

   /** Its threshold; the default one when it names none. */
   public ConfidenceThreshold threshold() {
      Matcher line = THRESHOLD.matcher(value);
      if (!line.find()) {
         return ConfidenceThreshold.unset();
      }
      return ConfidenceThreshold.written(line.group(2).replaceAll("^[\"']|[\"']$", ""));
   }

   /**
    * Whether the team allows Foundry to accept items on its own above its
    * threshold (E4.3, E1.13): only the top-level line {@code autoAccept: true}
    * does; an absent key and any other value allow nothing.
    */
   public boolean allowsAutomaticAcceptance() {
      return AUTOMATIC_ACCEPTANCE.matcher(value).find();
   }

   /** The same configuration with this threshold. */
   public ConfigurationText withThreshold(ConfidenceThreshold threshold) {
      Matcher line = THRESHOLD.matcher(value);
      if (!line.find()) {
         return new ConfigurationText(endedValue() + KEY + threshold.text() + ending());
      }
      return new ConfigurationText(
            value.substring(0, line.start()) + line.group(1) + threshold.text() + value.substring(line.end()));
   }

   private String endedValue() {
      return value.isEmpty() || value.endsWith("\n") ? value : value + ending();
   }

   /** The line ending the configuration writes: {@code \r\n} when it has one. */
   private String ending() {
      return value.contains("\r\n") ? "\r\n" : "\n";
   }
}
