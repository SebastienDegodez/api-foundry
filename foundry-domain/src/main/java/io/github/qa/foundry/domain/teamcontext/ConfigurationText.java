package io.github.qa.foundry.domain.teamcontext;

import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * The text of a team's {@code .foundry/config.yaml} (PRD §10), as written. It
 * reads its confidence threshold, the top-level key
 * {@code confidenceThreshold}, whether the team allows automatic acceptance,
 * {@code autoAccept: true}, and automatic merge, {@code autoMerge: true}, and
 * revises the threshold by replacing only the value on that line, or by adding
 * that line at its end when the key is absent: every other line stays byte for
 * byte (E5.3). It also revises, line by line, the pull request language
 * ({@code prLanguage}) and the retention of the traffic ({@code retentionDays}
 * of the block {@code traffic}) of the Settings screen (PRD §19, §11 Languages
 * and Données).
 */
public record ConfigurationText(String value) {
   private static final String KEY = "confidenceThreshold: ";
   private static final ConfigurationSetting LANGUAGE = ConfigurationSetting.topLevel("prLanguage");
   private static final ConfigurationSetting RETENTION = ConfigurationSetting.under("traffic", "retentionDays");
   private static final Pattern AUTOMATIC_ACCEPTANCE = Pattern.compile("^autoAccept:(.*)$", Pattern.MULTILINE);
   private static final Pattern AUTOMATIC_MERGE = Pattern.compile("^autoMerge:(.*)$", Pattern.MULTILINE);
   private static final Pattern ALLOWED = Pattern.compile("[ \\t]+true[ \\t]*(?:#.*)?");
   private static final Pattern DISABLED_ALGORITHMS = Pattern
         .compile("^disabledAlgorithms:[ \\t]*\\[([^\\]\\r\\n]*)\\]", Pattern.MULTILINE);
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
    * The identifiers of the algorithms the team switched off, in the order it
    * writes them, by its last top-level {@code disabledAlgorithms} list (E1.12);
    * none when it writes no such list. A name is taken without its quotes; an
    * empty one is ignored.
    */
   public List<String> disabledAlgorithms() {
      return last(DISABLED_ALGORITHMS)
            .map(list -> Arrays.stream(list.split(",")).map(String::strip)
                  .map(name -> name.replaceAll("^[\"']|[\"']$", "")).filter(name -> !name.isEmpty()).toList())
            .orElse(List.of());
   }

   /**
    * Whether the team allows Foundry to accept items on its own above its
    * threshold (E4.3, E1.13): only a single YAML document whose last top-level
    * {@code autoAccept} line says {@code true}, and which writes its
    * {@code confidenceThreshold} explicitly, does; an absent key, any other value,
    * a later {@code autoAccept: false} and a second document allow nothing.
    */
   public boolean allowsAutomaticAcceptance() {
      return isSingleDocument() && THRESHOLD.matcher(value).find() && allowedBy(AUTOMATIC_ACCEPTANCE);
   }

   /**
    * Whether the team also lets Foundry merge on the forge the pull request it
    * opened for a proposal the rule accepted whole (E4.3, E1.13): only while it
    * allows automatic acceptance, and only by its last top-level
    * {@code autoMerge: true} line; anything else allows nothing.
    */
   public boolean allowsAutomaticMerge() {
      return allowsAutomaticAcceptance() && allowedBy(AUTOMATIC_MERGE);
   }

   private boolean allowedBy(Pattern key) {
      return last(key).filter(allowed -> ALLOWED.matcher(allowed).matches()).isPresent();
   }

   private Optional<String> last(Pattern key) {
      return key.matcher(value).results().map(line -> line.group(1)).reduce((first, last) -> last);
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

   /** The same configuration with this pull request language. */
   public ConfigurationText withLanguage(PrLanguage language) {
      return new ConfigurationText(LANGUAGE.writtenIn(value, language.code()));
   }

   /** The same configuration with this retention of the traffic. */
   public ConfigurationText withRetention(RetentionDays retention) {
      return new ConfigurationText(RETENTION.writtenIn(value, retention.text()));
   }
}
