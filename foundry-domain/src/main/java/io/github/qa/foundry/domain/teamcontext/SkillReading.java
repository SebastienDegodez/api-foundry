package io.github.qa.foundry.domain.teamcontext;

import java.util.Arrays;
import java.util.Optional;

/**
 * A file of {@code .foundry/skills/} as it was read (E4.1): its
 * {@link SkillSource} and, when the file could be read, its
 * {@link SkillContent}. Untrusted: {@link #defect()} names what refuses it.
 */
public record SkillReading(SkillSource source, Optional<SkillContent> content) {
   /**
    * A file that could not be read: a link, too large, not UTF-8, no front matter.
    */
   public static SkillReading unreadable(SkillSource source) {
      return new SkillReading(source, Optional.empty());
   }

   /**
    * The first defect found, in the order of {@link SkillDefect}; none when it is
    * well formed.
    */
   public Optional<SkillDefect> defect() {
      return Arrays.stream(SkillDefect.values()).filter(defect -> defect.foundIn(this)).findFirst();
   }

   Optional<SkillHeading> heading() {
      return content.map(SkillContent::heading);
   }

   Optional<SkillName> name() {
      return heading().flatMap(SkillHeading::name).map(String::strip).flatMap(SkillName::named);
   }

   int characters() {
      return content.map(SkillContent::characters).orElse(0);
   }

   String instructions() {
      return content.map(SkillContent::instructions).orElse("");
   }
}
