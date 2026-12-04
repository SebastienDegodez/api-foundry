package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiCalled;
import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.application.design.port.AskedField;
import io.github.qa.foundry.application.design.port.AskedSkill;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoice;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoiceHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamSkills;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamSkillsHandler;
import io.github.qa.foundry.domain.design.AiValues;
import io.github.qa.foundry.domain.design.ExampleDesign;
import io.github.qa.foundry.domain.design.ExampleDesigner;
import io.github.qa.foundry.domain.design.GapAnswer;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.ValueField;
import io.github.qa.foundry.domain.design.ValueGaps;
import io.github.qa.foundry.domain.design.ValueOrigin;
import io.github.qa.foundry.domain.design.ValueResolution;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.TeamSkill;
import io.github.qa.foundry.domain.teamcontext.TeamSkills;
import java.util.List;
import java.util.Optional;
import java.util.regex.Pattern;
import java.util.stream.IntStream;

/**
 * Rank 6 of PRD §9 (E4.5): a team space that allows no AI, or names a provider
 * the instance does not enable for it, gets the design of ranks 1 to 5, and no
 * AI engine is asked. One whose provider is enabled for it gets a first design
 * that notes its gaps ({@link ValueGaps}); when there is one, the engine of
 * that provider is asked once about the gaps only (their operation, path, name
 * and schema, never a value), the call is kept in the team space's journal with
 * its input, skill, score and model version (§11 Audit), and the examples are
 * designed again with its answers the schema accepts. An engine that answers
 * nothing leaves the first design, the one without AI, and its call a score of
 * zero. A call the journal cannot keep is not used either: no AI value without
 * its trace, and the generation still completes without AI.
 *
 * <p>
 * Once the engine is asked, and only then, the skills and agents of the company
 * and of the team space are read ({@link RetrieveTeamSkills}, E4.1) and sent
 * with the gaps; a malformed one is left out, logged with its file and reason.
 * An answer naming one of the skills sent gives its value the origin
 * {@code ai <provider> <model> skill <name>@<commit>}; a name it was not sent
 * is ignored. The journal names the skills sent ({@link AiCallSkills}).
 */
final class AiGapFilling {
   private static final System.Logger LOG = System.getLogger(AiGapFilling.class.getName());
   private static final Pattern UNPRINTABLE = Pattern.compile("[\\p{Cntrl}\\u0080-\\u009F\\u2028\\u2029]");

   private final RetrieveAiChoiceHandler retrieveChoice;
   private final AiEngine engine;
   private final AiUsageJournal journal;
   private final RetrieveTeamSkillsHandler retrieveSkills;

   AiGapFilling(RetrieveAiChoiceHandler retrieveChoice, AiEngine engine, AiUsageJournal journal,
         RetrieveTeamSkillsHandler retrieveSkills) {
      this.retrieveChoice = retrieveChoice;
      this.engine = engine;
      this.journal = journal;
      this.retrieveSkills = retrieveSkills;
   }

   ExampleDesign design(TeamSpaceId teamSpaceId, ExampleDesigner designer, RestContract contract,
         ValueResolution resolution) {
      return retrieveChoice.handle(new RetrieveAiChoice(teamSpaceId)).provider()
            .flatMap(provider -> engine.enabled().stream().filter(enabled -> enabled.serves(provider, teamSpaceId))
                  .findFirst())
            .map(enabled -> filled(teamSpaceId, enabled, designer, contract, resolution))
            .orElseGet(() -> designer.design(contract, resolution));
   }

   private ExampleDesign filled(TeamSpaceId teamSpaceId, EnabledEngine enabled, ExampleDesigner designer,
         RestContract contract, ValueResolution resolution) {
      ValueGaps gaps = new ValueGaps();
      ExampleDesign first = designer.design(contract, resolution.with(gaps));
      if (gaps.fields().isEmpty()) {
         return first;
      }
      TeamSkills skills = skillsOf(teamSpaceId);
      List<AskedField> asked = gaps.fields().stream().map(AiGapFilling::asked).toList();
      Optional<AiAnswer> answer = engine.fill(
            new AiQuestion(enabled.provider(), asked, skills.skills().stream().map(AiGapFilling::asked).toList()));
      Optional<AiValues> values = answer.map(given -> gaps.filled(answers(enabled, given, skills)));
      boolean kept = journal.record(teamSpaceId,
            new AiCalled(enabled.provider(), answer.map(AiAnswer::model).orElse(enabled.model()),
                  AiCallSkills.of(skills), AiCallInput.of(asked),
                  values.map(gaps::scoreOf).orElseGet(gaps::unanswered)));
      if (!kept) {
         LOG.log(System.Logger.Level.WARNING,
               "The AI call of {0} could not be journaled: its answer is not used, the design stays without AI",
               teamSpaceId.value());
         return first;
      }
      return values.map(filled -> designer.design(contract, resolution.with(filled))).orElse(first);
   }

   /**
    * The team space's skills, each refused one logged with its file, its control
    * characters written {@code ?} so that a file name never forges a log line, and
    * its reason, never its content.
    */
   private TeamSkills skillsOf(TeamSpaceId teamSpaceId) {
      TeamSkills skills = retrieveSkills.handle(new RetrieveTeamSkills(teamSpaceId));
      skills.refusals()
            .forEach(refusal -> LOG.log(System.Logger.Level.WARNING,
                  "A skill of {0} is left out of the generation: {1} ({2})", teamSpaceId.value(),
                  printable(refusal.place().file()), refusal.defect().reason()));
      return skills;
   }

   /**
    * The text for one log line: a control character or a Unicode line or paragraph
    * separator becomes {@code ?}.
    */
   static String printable(String text) {
      return UNPRINTABLE.matcher(text).replaceAll("?");
   }

   /**
    * Each answer with its origin: the skill it names when it is one of those sent,
    * the provider and model alone otherwise.
    */
   private static List<Optional<GapAnswer>> answers(EnabledEngine enabled, AiAnswer given, TeamSkills skills) {
      return IntStream.range(0, given.values().size())
            .mapToObj(index -> given.values().get(index)
                  .map(json -> new GapAnswer(json,
                        given.skillAt(index).flatMap(skills::cited).map(TeamSkill::citation)
                              .map(skill -> ValueOrigin.suggestedBy(enabled.provider(), given.model(), skill))
                              .orElseGet(() -> ValueOrigin.suggestedBy(enabled.provider(), given.model())))))
            .toList();
   }

   private static AskedSkill asked(TeamSkill skill) {
      return new AskedSkill(skill.name().value(), skill.description(), skill.instructions());
   }

   private static AskedField asked(ValueField gap) {
      return new AskedField(gap.operation().value(), gap.path().text(), gap.name(), gap.schema().description());
   }
}
