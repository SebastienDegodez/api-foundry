package io.github.qa.foundry.domain.teamcontext;

import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * A scalar setting of a team's {@code .foundry/config.yaml} (PRD §10): a
 * top-level key ({@code prLanguage}) or a key of one top-level block written as
 * a block ({@code traffic:} then its indented lines, {@code retentionDays}). It
 * writes a new value line by line (E5.3): replaced in place; added as the first
 * line of its block, at the indentation of the block's lines; added at the end
 * of the file, with its block when there is none. Every other line stays byte
 * for byte. A block written inline, or a value line holding more than the value
 * and a comment, cannot be changed line by line: {@link SettingNotEditable}.
 * What the file then reads is checked by the YAML reader of the runtime, not
 * here.
 */
public record ConfigurationSetting(String block, String key) {
   private static final String TOP_LEVEL = "";
   private static final String VALUE = "(\"[^\"\\r\\n]*\"|'[^'\\r\\n]*'|[^\\s#]*)";
   private static final String COMMENT = "(?:[ \\t]+#[^\\r\\n]*)?\\r?$";
   private static final String INDENTATION = "  ";

   /** A key at the top level of the file. */
   public static ConfigurationSetting topLevel(String key) {
      return new ConfigurationSetting(TOP_LEVEL, key);
   }

   /** A key of a top-level block. */
   public static ConfigurationSetting under(String block, String key) {
      return new ConfigurationSetting(block, key);
   }

   /** That text with this value written for the setting. */
   public String writtenIn(String text, String value) {
      if (!isTopLevel() && header("[ \\t]*[^\\s#]").matcher(text).find()) {
         throw new SettingNotEditable(name());
      }
      return section(text).map(section -> section.written(key, value, name())).orElseGet(() -> appended(text, value));
   }

   private Optional<ConfigurationSection> section(String text) {
      if (isTopLevel()) {
         return Optional.of(ConfigurationSection.whole(text));
      }
      Matcher header = header("[ \\t]*(?:#[^\\r\\n]*)?(?:\\r?\\n|\\z)").matcher(text);
      return Optional.of(header).filter(Matcher::find).map(found -> ConfigurationSection.from(text, found.end()));
   }

   private Pattern header(String rest) {
      return Pattern.compile("^" + Pattern.quote(block) + ":" + rest, Pattern.MULTILINE);
   }

   /** The setting added at the end of the file, with its block when it has one. */
   private String appended(String text, String value) {
      String ending = ConfigurationSection.endingOf(text);
      String ended = text.isEmpty() || text.endsWith("\n") ? text : text + ending;
      String line = key + ": " + value + ending;
      return ended + (isTopLevel() ? line : block + ":" + ending + INDENTATION + line);
   }

   /** {@code prLanguage}, {@code traffic.retentionDays}. */
   private String name() {
      return isTopLevel() ? key : block + "." + key;
   }

   private boolean isTopLevel() {
      return block.isEmpty();
   }

   /**
    * The lines a key is read from: the whole file, or the indented lines of a
    * block, which always start after its header line.
    */
   private record ConfigurationSection(String text, Span span) {
      private static final Pattern NEXT_TOP_LEVEL = Pattern.compile("^[^\\s#]", Pattern.MULTILINE);
      private static final Pattern INDENTED = Pattern.compile("^([ \\t]+)[^\\s#]", Pattern.MULTILINE);

      static ConfigurationSection whole(String text) {
         return new ConfigurationSection(text, new Span(0, text.length()));
      }

      /** The block whose lines start there, up to the next top-level line. */
      static ConfigurationSection from(String text, int start) {
         Matcher next = NEXT_TOP_LEVEL.matcher(text).region(start, text.length());
         return new ConfigurationSection(text, new Span(start, next.find() ? next.start() : text.length()));
      }

      static String endingOf(String text) {
         return text.contains("\r\n") ? "\r\n" : "\n";
      }

      /**
       * The line of the key, its value alone or followed by a comment; a line holding
       * anything else (an anchor, a tag, a second word) is
       * {@link SettingNotEditable}: it would not be revised line by line.
       */
      Optional<Matcher> line(String key, String setting) {
         Optional<Matcher> plain = found(key, VALUE + COMMENT);
         if (plain.isEmpty() && found(key, "").isPresent()) {
            throw new SettingNotEditable(setting);
         }
         return plain;
      }

      String written(String key, String value, String setting) {
         return line(key, setting)
               .map(found -> text.substring(0, found.start(2)) + value + text.substring(found.end(2)))
               .orElseGet(() -> inserted(key, value));
      }

      private Optional<Matcher> found(String key, String rest) {
         Matcher line = Pattern
               .compile("^(" + Pattern.quote(indentation() + key) + ":[ \\t]*)" + rest, Pattern.MULTILINE).matcher(text)
               .region(span.start(), span.end());
         return Optional.of(line).filter(Matcher::find);
      }

      /** The key added as the first line of a block; at the end of the file. */
      private String inserted(String key, String value) {
         int at = isWhole() ? text.length() : span.start();
         String ending = endingOf(text);
         String before = text.substring(0, at);
         String ended = before.isEmpty() || before.endsWith("\n") ? before : before + ending;
         return ended + indentation() + key + ": " + value + ending + text.substring(at);
      }

      /** The indentation of the block's first line; none for the whole file. */
      private String indentation() {
         if (isWhole()) {
            return TOP_LEVEL;
         }
         Matcher indented = INDENTED.matcher(text).region(span.start(), span.end());
         return indented.find() ? indented.group(1) : INDENTATION;
      }

      private boolean isWhole() {
         return span.start() == 0;
      }
   }

   /** Where the lines of a section start and end in the text. */
   private record Span(int start, int end) {
   }
}
