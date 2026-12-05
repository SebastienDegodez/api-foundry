package io.github.qa.foundry.application.design.command;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.teamcontext.SkillContent;
import io.github.qa.foundry.domain.teamcontext.SkillHeading;
import io.github.qa.foundry.domain.teamcontext.SkillPlace;
import io.github.qa.foundry.domain.teamcontext.SkillReading;
import io.github.qa.foundry.domain.teamcontext.SkillScope;
import io.github.qa.foundry.domain.teamcontext.SkillSource;
import io.github.qa.foundry.domain.teamcontext.SkillVersion;
import io.github.qa.foundry.domain.teamcontext.TeamSkills;
import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/** The skill an AI call's journal names (§11 Audit, E4.1). */
class AiCallSkillsTest {
   private static final String COMMIT = "a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4";

   @Test
   void withoutSkillTheCallIsFoundrysOwnGapFilling() {
      assertEquals("gap-filling", AiCallSkills.of(TeamSkills.none()));
   }

   @Test
   void theSkillsSentAreNamedWithTheirCommit() {
      assertEquals("acme-contract-numbers, payments-iban-rules@a41f9c2",
            AiCallSkills.of(TeamSkills.loaded(List.of(skill(SkillScope.COMPANY, "acme-contract-numbers", ""),
                  skill(SkillScope.TEAM, "payments-iban-rules", COMMIT)))));
   }

   @Test
   void manySkillsAreCutWithinTheBoundNamingHowManyMore() {
      TeamSkills skills = TeamSkills.loaded(IntStream.range(0, 20)
            .mapToObj(index -> skill(SkillScope.TEAM, "skill-" + index + "-" + "x".repeat(40), COMMIT)).toList());

      String named = AiCallSkills.of(skills);

      assertTrue(named.length() <= AiCallSkills.LONGEST, named.length() + " " + named);
      assertTrue(named.endsWith(" … and 12 more"), named);
      assertTrue(named.startsWith("skill-0-"), named);
   }

   @Test
   void skillsOfExactlyTheBoundAreAllNamedAndOneCharacterMoreCutsThem() {
      assertEquals(AiCallSkills.LONGEST, AiCallSkills.of(sevenSkills(60)).length());
      assertTrue(AiCallSkills.of(sevenSkills(61)).endsWith(" … and 1 more"), AiCallSkills.of(sevenSkills(61)));
      assertTrue(AiCallSkills.of(sevenSkills(61)).length() <= AiCallSkills.LONGEST);
   }

   /**
    * Six names of 64 characters and one of the given length, each cited with a
    * commit.
    */
   private static TeamSkills sevenSkills(int last) {
      List<SkillReading> skills = new java.util.ArrayList<>(IntStream.range(0, 6)
            .mapToObj(index -> skill(SkillScope.TEAM, (char) ('a' + index) + "x".repeat(63), COMMIT)).toList());
      skills.add(skill(SkillScope.TEAM, "z" + "x".repeat(last - 1), COMMIT));
      return TeamSkills.loaded(skills);
   }

   private static SkillReading skill(SkillScope scope, String name, String commit) {
      return new SkillReading(
            new SkillSource(new SkillPlace(scope, ".foundry/skills/" + name + "/SKILL.md"),
                  SkillVersion.atCommit(commit)),
            Optional.of(new SkillContent(new SkillHeading(Optional.of(name), Optional.of("d")), "i")));
   }
}
