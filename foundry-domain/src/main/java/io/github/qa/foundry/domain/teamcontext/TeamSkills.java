package io.github.qa.foundry.domain.teamcontext;

import java.util.Comparator;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * The skills and agents a team space applies through its AI, and those refused
 * (E4.1). Loaded company first, then team, each in the order of its files; a
 * reading with a defect is refused naming its file, and so is a skill whose
 * name an earlier one took ({@link SkillDefect#NAME_TAKEN}: a team cannot
 * replace a company skill) or one beyond {@value #MOST_SKILLS} skills or
 * {@value #MOST_CHARACTERS} characters of names, descriptions and instructions
 * all together ({@link SkillDefect#BEYOND_BOUND}): all it accepts fits in the
 * prompt, so a skill cited or journaled is always one sent. A refusal never
 * stops a generation.
 */
public final class TeamSkills {
   static final int MOST_SKILLS = 20;
   static final int MOST_CHARACTERS = 12_000;
   private static final TeamSkills NONE = new TeamSkills(List.of(), List.of());

   private final List<TeamSkill> skills;
   private final List<SkillRefusal> refusals;

   private TeamSkills(List<TeamSkill> skills, List<SkillRefusal> refusals) {
      this.skills = List.copyOf(skills);
      this.refusals = List.copyOf(refusals);
   }

   public static TeamSkills none() {
      return NONE;
   }

   /** The skills of these readings, the refused ones apart. */
   public static TeamSkills loaded(List<SkillReading> readings) {
      return readings.stream()
            .sorted(Comparator.comparing((SkillReading reading) -> reading.source().place().scope())
                  .thenComparing(reading -> reading.source().place().file()))
            .reduce(NONE, TeamSkills::adding, (first, second) -> second);
   }

   public List<TeamSkill> skills() {
      return skills;
   }

   public List<SkillRefusal> refusals() {
      return refusals;
   }

   /**
    * The skill an AI answer names, when it is one of these; none for any other
    * name: an answer is untrusted.
    */
   public Optional<TeamSkill> cited(String name) {
      return skills.stream().filter(skill -> skill.name().value().equals(name)).findFirst();
   }

   private TeamSkills adding(SkillReading reading) {
      Optional<SkillDefect> defect = reading.defect().or(() -> taken(reading)).or(() -> beyondBound(reading));
      return defect.map(found -> refusing(new SkillRefusal(reading.source().place(), found)))
            .orElseGet(() -> accepting(new TeamSkill(reading.source(), reading.content().orElseThrow())));
   }

   private Optional<SkillDefect> taken(SkillReading reading) {
      return reading.name().filter(name -> cited(name.value()).isPresent()).map(name -> SkillDefect.NAME_TAKEN);
   }

   private Optional<SkillDefect> beyondBound(SkillReading reading) {
      int characters = skills.stream().mapToInt(TeamSkill::characters).sum();
      return Optional.of(SkillDefect.BEYOND_BOUND)
            .filter(bound -> skills.size() >= MOST_SKILLS || characters + reading.characters() > MOST_CHARACTERS);
   }

   private TeamSkills refusing(SkillRefusal refusal) {
      return new TeamSkills(skills, Stream.concat(refusals.stream(), Stream.of(refusal)).toList());
   }

   private TeamSkills accepting(TeamSkill skill) {
      return new TeamSkills(Stream.concat(skills.stream(), Stream.of(skill)).toList(), refusals);
   }
}
