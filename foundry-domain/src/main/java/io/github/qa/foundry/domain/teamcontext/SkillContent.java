package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.CredentialName;
import java.util.regex.Pattern;
import java.util.stream.Stream;

/**
 * What a skill or an agent says (E4.1): its {@link SkillHeading} and its
 * instructions, the Markdown after its front matter, trimmed. Untrusted:
 * {@link SkillReading} checks it.
 */
public record SkillContent(SkillHeading heading, String instructions) {
   /**
    * A line giving a value, on that line, to a name of at most three words, in a
    * list, a quote, quoted or in bold, or exported: {@code apiKey: sk-…},
    * {@code - token = x}, {@code "password": "…"}, {@code **apiKey**: sk-…},
    * {@code API key: sk-…}, {@code export GITHUB_TOKEN=ghp_…}.
    */
   private static final Pattern ASSIGNMENT = Pattern.compile(
         "^[ \\t]*(?:[-*+>][ \\t]*)*(?:export[ \\t]+)?[*_\"'`]*([A-Za-z0-9_.-]+(?:[ \\t]+[A-Za-z0-9_.-]+){0,2})"
               + "[*_\"'`]*[ \\t]*[:=][ \\t]*\\S",
         Pattern.MULTILINE);
   /**
    * A table row giving a value to the name in its first cell:
    * {@code | token | abc |}.
    */
   private static final Pattern TABLE_ROW = Pattern.compile("^[ \\t]*\\|[ \\t]*([^|\\n]+?)[ \\t]*\\|[ \\t]*[^|\\s]",
         Pattern.MULTILINE);
   private static final char LINE_FEED = '\n';
   private static final char TAB = '\t';

   public SkillContent {
      instructions = instructions.strip();
   }

   /**
    * Whether a line of its description or of its instructions, both sent to the AI
    * provider and the description shown, gives a value to a credential name, as
    * {@link CredentialName} reads it: such a skill is never sent (§11 Données).
    */
   public boolean holdsSecret() {
      String said = said();
      return Stream.of(ASSIGNMENT, TABLE_ROW).flatMap(pattern -> pattern.matcher(said).results())
            .anyMatch(found -> new CredentialName(found.group(1)).isCredential());
   }

   /**
    * Whether its description or its instructions hold a control character other
    * than a line feed or a tab: a {@code NUL} would stop the engine's command
    * line, for every team.
    */
   public boolean holdsControlCharacter() {
      return said().chars()
            .anyMatch(character -> Character.isISOControl(character) && character != LINE_FEED && character != TAB);
   }

   /**
    * How many characters it sends: its name, its description and its instructions.
    */
   int characters() {
      return heading.name().map(String::strip).orElse("").length() + description().length() + instructions.length();
   }

   private String said() {
      return description() + LINE_FEED + instructions;
   }

   private String description() {
      return heading.description().map(String::strip).orElse("");
   }
}
