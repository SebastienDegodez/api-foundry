package io.github.qa.foundry.domain.teamcontext;

import java.util.Optional;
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
   private static final Pattern AUTOMATIC_ACCEPTANCE = Pattern.compile("^autoAccept:(.*)$", Pattern.MULTILINE);
   private static final Pattern ALLOWED = Pattern.compile("[ \\t]*true[ \\t]*(?:#.*)?");
   private static final Pattern DOCUMENT_MARKER = Pattern.compile("^(?:---|\\.\\.\\.)(?:[ \\t].*)?$",
         Pattern.MULTILINE);
   private static final Pattern CONTENT = Pattern.compile("^[ \\t]*[^\\s#]", Pattern.MULTILINE);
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
    * threshold (E4.3, E1.13): only a single YAML document whose last top-level
    * {@code autoAccept} line says {@code true}, and which writes its
    * {@code confidenceThreshold} explicitly, does; an absent key, any other value,
    * a later {@code autoAccept: false} and a second document allow nothing.
    */
   public boolean allowsAutomaticAcceptance() {
      return isSingleDocument() && THRESHOLD.matcher(value).find()
            && lastAutomaticAcceptance().filter(allowed -> ALLOWED.matcher(allowed).matches()).isPresent();
   }

   private Optional<String> lastAutomaticAcceptance() {
      return AUTOMATIC_ACCEPTANCE.matcher(value).results().map(line -> line.group(1)).reduce((first, last) -> last);
   }

   /** No document marker after its first content: a leading {@code ---} only. */
   private boolean isSingleDocument() {
      return DOCUMENT_MARKER.matcher(value).results()
            .noneMatch(marker -> CONTENT.matcher(value.substring(0, marker.start())).find());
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
