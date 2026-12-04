package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.CredentialName;

/**
 * What a skill or an agent says (E4.1): its {@link SkillHeading} and its
 * instructions, the Markdown after its front matter, trimmed. Untrusted:
 * {@link SkillReading} checks it.
 */
public record SkillContent(SkillHeading heading, String instructions) {
   private static final char LINE_FEED = '\n';
   private static final char TAB = '\t';

   public SkillContent {
      instructions = instructions.strip();
   }

   /**
    * Whether a line of its description or of its instructions, both sent to the AI
    * provider and the description shown, gives a value to a credential name, as
    * {@link CredentialName} reads it ({@link SkillLine}): such a skill is never
    * sent (§11 Données).
    */
   public boolean holdsSecret() {
      return said().lines().map(SkillLine::new).anyMatch(SkillLine::givesACredential);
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
