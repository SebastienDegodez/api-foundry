package io.github.qa.foundry.domain.teamcontext;

import java.util.Optional;
import java.util.function.Predicate;

/**
 * Why a skill or an agent is refused (E4.1), in the order a reading is checked:
 * the first defect found names the refusal, its reason the code the screen
 * shows in the person's language. {@link #NAME_TAKEN} and {@link #BEYOND_BOUND}
 * are found by {@link TeamSkills}, among the others.
 */
public enum SkillDefect {
   FILE_NOT_READABLE("SkillFileNotReadable", reading -> reading.content().isEmpty()), NAME_MISSING("SkillNameMissing",
         reading -> text(reading.heading().flatMap(SkillHeading::name)).isEmpty()), NAME_INVALID("SkillNameInvalid",
               reading -> reading.name().isEmpty()), NAME_NOT_ITS_FILE("SkillNameNotItsFile", reading -> !reading.name()
                     .map(SkillName::value).equals(reading.source().place().nameOfItsFile())), DESCRIPTION_MISSING(
                           "SkillDescriptionMissing",
                           reading -> text(reading.heading().flatMap(SkillHeading::description))
                                 .isEmpty()), DESCRIPTION_TOO_LONG(
                                       "SkillDescriptionTooLong",
                                       reading -> text(reading.heading().flatMap(SkillHeading::description)).orElse("")
                                             .length() > Limits.LONGEST_DESCRIPTION), INSTRUCTIONS_MISSING(
                                                   "SkillInstructionsMissing",
                                                   reading -> reading.instructions().isEmpty()), INSTRUCTIONS_TOO_LONG(
                                                         "SkillInstructionsTooLong",
                                                         reading -> reading.instructions()
                                                               .length() > Limits.LONGEST_INSTRUCTIONS), HOLDS_CONTROL_CHARACTER(
                                                                     "SkillHoldsControlCharacter",
                                                                     reading -> reading.content()
                                                                           .filter(SkillContent::holdsControlCharacter)
                                                                           .isPresent()), HOLDS_SECRET(
                                                                                 "SkillHoldsSecret",
                                                                                 reading -> reading.content()
                                                                                       .filter(
                                                                                             SkillContent::holdsSecret)
                                                                                       .isPresent()), NAME_TAKEN(
                                                                                             "SkillNameTaken",
                                                                                             reading -> false), BEYOND_BOUND(
                                                                                                   "SkillsBeyondBound",
                                                                                                   reading -> false);

   private final String reason;
   private final Predicate<SkillReading> found;

   SkillDefect(String reason, Predicate<SkillReading> found) {
      this.reason = reason;
      this.found = found;
   }

   /** The code of the refusal: {@code SkillDescriptionMissing}. */
   public String reason() {
      return reason;
   }

   boolean foundIn(SkillReading reading) {
      return found.test(reading);
   }

   private static Optional<String> text(Optional<String> value) {
      return value.map(String::strip).filter(stripped -> !stripped.isEmpty());
   }

   /** The bounds of one skill's texts. */
   static final class Limits {
      static final int LONGEST_DESCRIPTION = 1024;
      static final int LONGEST_INSTRUCTIONS = 6000;

      private Limits() {
      }
   }
}
