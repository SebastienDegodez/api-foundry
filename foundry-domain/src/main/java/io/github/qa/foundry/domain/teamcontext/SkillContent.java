package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.CredentialName;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * What a skill or an agent says (E4.1): its {@link SkillHeading} and its
 * instructions, the Markdown after its front matter, trimmed. Untrusted:
 * {@link SkillReading} checks it.
 */
public record SkillContent(SkillHeading heading, String instructions) {
   /**
    * A line giving a value to a name: {@code apiKey: sk-…}, {@code - token = x},
    * {@code "password": "…"}.
    */
   private static final Pattern ASSIGNMENT = Pattern
         .compile("^\\s*(?:[-*>]\\s*)*[\"'`]?([A-Za-z0-9_.-]+)[\"'`]?\\s*[:=]\\s*\\S", Pattern.MULTILINE);

   public SkillContent {
      instructions = instructions.strip();
   }

   /**
    * Whether a line of its instructions gives a value to a credential name, as
    * {@link CredentialName} reads it: such a skill is never sent to an AI provider
    * (§11 Données).
    */
   public boolean holdsSecret() {
      Matcher assignment = ASSIGNMENT.matcher(instructions);
      return assignment.results().anyMatch(found -> new CredentialName(found.group(1)).isCredential());
   }
}
