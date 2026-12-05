package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiCallReason;
import io.github.qa.foundry.application.design.port.AiCalled;
import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiOutputs;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.application.design.port.AskedField;
import io.github.qa.foundry.application.design.port.AskedSkill;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoice;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoiceHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamSkills;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamSkillsHandler;
import io.github.qa.foundry.domain.design.AiScore;
import io.github.qa.foundry.domain.design.AskedWith;
import io.github.qa.foundry.domain.design.ExampleDesign;
import io.github.qa.foundry.domain.design.ExampleDesigner;
import io.github.qa.foundry.domain.design.GapAnswer;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.ValueField;
import io.github.qa.foundry.domain.design.ValueGaps;
import io.github.qa.foundry.domain.design.ValueOrigin;
import io.github.qa.foundry.domain.design.ValueResolution;
import io.github.qa.foundry.domain.design.WrittenAiOutputs;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.TeamSkill;
import io.github.qa.foundry.domain.teamcontext.TeamSkills;
import java.util.List;
import java.util.Optional;
import java.util.function.UnaryOperator;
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
 * Once a design has a gap, the skills and agents of the company and of the team
 * space are read ({@link RetrieveTeamSkills}, E4.1) and sent with the gaps; a
 * malformed one is left out, logged with its file and reason. An answer naming
 * one of the skills sent gives its value the origin
 * {@code ai <provider> <model> skill <name>@<commit>}; a name it was not sent
 * is ignored. The journal names the skills sent ({@link AiCallSkills}).
 *
 * <p>
 * An AI output is written once and regenerated only on request (E1.7): the
 * answers of a journaled call are kept per team space, provider and API
 * ({@link AiOutputs}), by operation with the print of what it was asked. The
 * next generation takes them again for every operation asked the same, with the
 * same model and skills ({@link AskedWith}), without calling the engine; only
 * the operations never answered, or whose gaps changed since, are asked, and
 * the journal keeps that call with its reason. A person who asks for the AI
 * again ({@link AiRegeneration#REQUESTED}) gets every gap asked, its answers
 * replacing the written ones, the call journaled as a requested regeneration.
 * Outputs that cannot be read count as none; a failure to keep them is logged
 * and leaves the generation as it is.
 */
final class AiGapFilling {
   private static final System.Logger LOG = System.getLogger(AiGapFilling.class.getName());
   /**
    * What no written output was asked with: the score counts the answers just
    * given.
    */
   private static final AskedWith NOTHING = new AskedWith("", List.of());
   private static final Pattern UNPRINTABLE = Pattern.compile("[\\p{Cntrl}\\u0080-\\u009F\\u2028\\u2029]");

   private final RetrieveAiChoiceHandler retrieveChoice;
   private final AiEngine engine;
   private final AiUsageJournal journal;
   private final RetrieveTeamSkillsHandler retrieveSkills;
   private final AiOutputs outputs;

   AiGapFilling(RetrieveAiChoiceHandler retrieveChoice, AiEngine engine, AiUsageJournal journal,
         RetrieveTeamSkillsHandler retrieveSkills, AiOutputs outputs) {
      this.retrieveChoice = retrieveChoice;
      this.engine = engine;
      this.journal = journal;
      this.retrieveSkills = retrieveSkills;
      this.outputs = outputs;
   }

   ExampleDesign design(TeamSpaceId teamSpaceId, ExampleDesigner designer, RestContract contract,
         ValueResolution resolution, AiRegeneration regeneration) {
      return retrieveChoice.handle(new RetrieveAiChoice(teamSpaceId)).provider().flatMap(
            provider -> engine.enabled().stream().filter(enabled -> enabled.serves(provider, teamSpaceId)).findFirst())
            .map(enabled -> filled(new Asking(teamSpaceId, enabled, regeneration), designer, contract, resolution))
            .orElseGet(() -> designer.design(contract, resolution));
   }

   private ExampleDesign filled(Asking asking, ExampleDesigner designer, RestContract contract,
         ValueResolution resolution) {
      ValueGaps gaps = new ValueGaps();
      ExampleDesign first = designer.design(contract, resolution.with(gaps));
      if (gaps.fields().isEmpty()) {
         return first;
      }
      ApiIdentity api = contract.api();
      TeamSkills skills = skillsOf(asking.teamSpaceId());
      AskedWith askedWith = new AskedWith(asking.enabled().model(),
            skills.skills().stream().map(AiGapFilling::sent).toList());
      WrittenAiOutputs written = writtenOf(asking, api);
      List<ValueField> asked = asking.regeneration() == AiRegeneration.REQUESTED
            ? gaps.fields()
            : written.unwritten(gaps.fields(), askedWith);
      List<Optional<GapAnswer>> given = List.of();
      if (!asked.isEmpty()) {
         Optional<List<Optional<GapAnswer>>> answered = asked(asking, skills, gaps, asked);
         answered.ifPresent(answers -> write(asking, api, current -> current.with(asked, askedWith, answers)));
         given = answered.orElseGet(List::of);
      }
      List<Optional<GapAnswer>> answers = written.answers(gaps.fields(), askedWith, asked, given);
      return designer.design(contract, resolution.with(gaps.filled(answers)));
   }

   /**
    * The engine's answers about the gaps asked, in their order, once its call is
    * journaled; none when it answered nothing or its call could not be journaled.
    */
   private Optional<List<Optional<GapAnswer>>> asked(Asking asking, TeamSkills skills, ValueGaps gaps,
         List<ValueField> asked) {
      EnabledEngine enabled = asking.enabled();
      List<AskedField> fields = asked.stream().map(AiGapFilling::asked).toList();
      Optional<AiAnswer> answer = engine.fill(
            new AiQuestion(enabled.provider(), fields, skills.skills().stream().map(AiGapFilling::asked).toList()));
      Optional<List<Optional<GapAnswer>>> given = answer.map(reply -> answers(enabled, reply, skills));
      AiScore score = given
            .map(answers -> gaps
                  .scoreOf(gaps.filled(WrittenAiOutputs.none().answers(gaps.fields(), NOTHING, asked, answers))))
            .map(scored -> new AiScore(scored.accepted(), asked.size())).orElseGet(() -> new AiScore(0, asked.size()));
      boolean kept = journal.record(asking.teamSpaceId(),
            new AiCalled(enabled.provider(), answer.map(AiAnswer::model).orElse(enabled.model()),
                  AiCallSkills.of(skills), AiCallInput.of(fields), score, asking.reason()));
      if (!kept) {
         LOG.log(System.Logger.Level.WARNING,
               "The AI call of {0} could not be journaled: its answer is not used, the design stays without it",
               asking.teamSpaceId().value());
         return Optional.empty();
      }
      return given;
   }

   /**
    * A skill as the AI reads it: its name, description and instructions, so that
    * only a change to what it says asks the AI again, never a commit that left it
    * as it was, and an edit is seen even where the folder has no commit.
    */
   static String sent(TeamSkill skill) {
      return skill.name().value() + '\u0000' + skill.description() + '\u0000' + skill.instructions();
   }

   private WrittenAiOutputs writtenOf(Asking asking, ApiIdentity api) {
      try {
         return outputs.written(asking.teamSpaceId(), asking.enabled().provider(), api);
      } catch (RuntimeException unreadable) {
         LOG.log(System.Logger.Level.WARNING, "The AI outputs of {0} cannot be read, the AI is asked again: {1}",
               asking.teamSpaceId().value(), unreadable.getClass().getSimpleName());
         return WrittenAiOutputs.none();
      }
   }

   private void write(Asking asking, ApiIdentity api, UnaryOperator<WrittenAiOutputs> change) {
      try {
         outputs.update(asking.teamSpaceId(), asking.enabled().provider(), api, change);
      } catch (RuntimeException failed) {
         LOG.log(System.Logger.Level.WARNING,
               "The AI outputs of {0} cannot be kept, the next generation asks the AI again: {1}",
               asking.teamSpaceId().value(), failed.getClass().getSimpleName());
      }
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

   /** Who asks which engine, and whether a person asked for the AI again. */
   private record Asking(TeamSpaceId teamSpaceId, EnabledEngine enabled, AiRegeneration regeneration) {
      AiCallReason reason() {
         return regeneration == AiRegeneration.REQUESTED
               ? AiCallReason.REQUESTED_REGENERATION
               : AiCallReason.UNWRITTEN_GAPS;
      }
   }

   private static AskedSkill asked(TeamSkill skill) {
      return new AskedSkill(skill.name().value(), skill.description(), skill.instructions());
   }

   private static AskedField asked(ValueField gap) {
      return new AskedField(gap.operation().value(), gap.path().text(), gap.name(), gap.schema().description());
   }
}
