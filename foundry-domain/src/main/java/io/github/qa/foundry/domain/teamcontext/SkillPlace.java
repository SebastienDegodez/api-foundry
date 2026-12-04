package io.github.qa.foundry.domain.teamcontext;

import java.util.Optional;

/**
 * Where a skill or an agent is (E4.1): its {@link SkillScope} and its file, as
 * the repository names it
 * ({@code .foundry/skills/payments-iban-rules/SKILL.md},
 * {@code .foundry/skills/reviewer.agent.md}). Its kind and the name it must
 * carry come from its file.
 */
public record SkillPlace(SkillScope scope, String file) {
   static final String SKILL_FILE = "/SKILL.md";
   static final String AGENT_SUFFIX = ".agent.md";

   /** A skill when its file is {@code <name>/SKILL.md}, an agent otherwise. */
   public SkillKind kind() {
      if (file.endsWith(SKILL_FILE)) {
         return SkillKind.SKILL;
      }
      return SkillKind.AGENT;
   }

   /**
    * The name its file gives: its folder for a skill, its file without
    * {@code .agent.md} for an agent.
    */
   public Optional<String> nameOfItsFile() {
      if (kind() == SkillKind.SKILL) {
         String folder = file.substring(0, file.length() - SKILL_FILE.length());
         return Optional.of(folder.substring(folder.lastIndexOf('/') + 1));
      }
      return Optional.of(file.substring(file.lastIndexOf('/') + 1)).filter(name -> name.endsWith(AGENT_SUFFIX))
            .map(name -> name.substring(0, name.length() - AGENT_SUFFIX.length()));
   }
}
