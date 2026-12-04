package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiCalled;
import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.application.design.port.AskedField;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoice;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoiceHandler;
import io.github.qa.foundry.domain.design.AiValues;
import io.github.qa.foundry.domain.design.ExampleDesign;
import io.github.qa.foundry.domain.design.ExampleDesigner;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.ValueField;
import io.github.qa.foundry.domain.design.ValueGaps;
import io.github.qa.foundry.domain.design.ValueOrigin;
import io.github.qa.foundry.domain.design.ValueResolution;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Optional;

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
 * zero.
 */
final class AiGapFilling {
   /** What the engine is asked to do: Foundry's own gap filling (E4.5). */
   static final String SKILL = "gap-filling";

   private final RetrieveAiChoiceHandler retrieveChoice;
   private final AiEngine engine;
   private final AiUsageJournal journal;

   AiGapFilling(RetrieveAiChoiceHandler retrieveChoice, AiEngine engine, AiUsageJournal journal) {
      this.retrieveChoice = retrieveChoice;
      this.engine = engine;
      this.journal = journal;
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
      List<AskedField> asked = gaps.fields().stream().map(AiGapFilling::asked).toList();
      Optional<AiAnswer> answer = engine.fill(new AiQuestion(enabled.provider(), asked));
      Optional<AiValues> values = answer
            .map(given -> gaps.filled(ValueOrigin.suggestedBy(enabled.provider(), given.model()), given.values()));
      journal.record(teamSpaceId, new AiCalled(enabled.provider(), answer.map(AiAnswer::model).orElse(enabled.model()),
            SKILL, AiCallInput.of(asked), values.map(gaps::scoreOf).orElseGet(gaps::unanswered)));
      return values.map(filled -> designer.design(contract, resolution.with(filled))).orElse(first);
   }

   private static AskedField asked(ValueField gap) {
      return new AskedField(gap.operation().value(), gap.path().text(), gap.name(), gap.schema().description());
   }
}
