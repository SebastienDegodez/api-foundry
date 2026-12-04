package io.github.qa.foundry.domain.teamcontext;

import java.util.Optional;
import java.util.regex.Pattern;

/**
 * The name of a skill or an agent of the company or of a team (E4.1):
 * {@code payments-iban-rules}. Lower-case letters and digits in words joined by
 * single {@code -}, at most {@value #LONGEST} characters, as the Agent Skills
 * format names a skill: an untrusted name is never taken for a skill.
 */
public record SkillName(String value) {
   static final int LONGEST = 64;
   private static final Pattern SHAPE = Pattern.compile("[a-z0-9]+(?:-[a-z0-9]+)*");

   public SkillName {
      if (!fits(value)) {
         throw new IllegalArgumentException("A skill name is lower-case words joined by -, at most " + LONGEST);
      }
   }

   /** The skill of this name; none for a name out of shape or bounds. */
   public static Optional<SkillName> named(String value) {
      return Optional.ofNullable(value).filter(SkillName::fits).map(SkillName::new);
   }

   private static boolean fits(String value) {
      return value != null && value.length() <= LONGEST && SHAPE.matcher(value).matches();
   }
}
