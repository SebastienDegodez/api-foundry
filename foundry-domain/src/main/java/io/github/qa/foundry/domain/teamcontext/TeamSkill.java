package io.github.qa.foundry.domain.teamcontext;

/**
 * A skill or an agent a team space applies through its AI (E4.1): well formed,
 * as {@link TeamSkills} accepted it, with where and at which commit it was
 * read. Built only from a reading without defect.
 */
public final class TeamSkill {
   private final SkillSource source;
   private final SkillContent content;

   TeamSkill(SkillSource source, SkillContent content) {
      this.source = source;
      this.content = content;
   }

   public SkillName name() {
      return new SkillName(content.heading().name().orElseThrow().strip());
   }

   public String description() {
      return content.heading().description().orElseThrow().strip();
   }

   public String instructions() {
      return content.instructions();
   }

   int characters() {
      return content.characters();
   }

   public SkillPlace place() {
      return source.place();
   }

   public SkillVersion version() {
      return source.version();
   }

   /**
    * How a value it produced cites it (E4.1, §11 Audit): {@code <name>@<commit>},
    * the commit's first 7 characters; {@code <name>} without a commit.
    */
   public String citation() {
      return name().value() + source.version().cited().map(commit -> "@" + commit).orElse("");
   }
}
