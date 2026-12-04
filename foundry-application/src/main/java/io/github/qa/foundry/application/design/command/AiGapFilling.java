package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.AskedField;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoice;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoiceHandler;
import io.github.qa.foundry.domain.design.ExampleDesign;
import io.github.qa.foundry.domain.design.ExampleDesigner;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.ValueField;
import io.github.qa.foundry.domain.design.ValueGaps;
import io.github.qa.foundry.domain.design.ValueOrigin;
import io.github.qa.foundry.domain.design.ValueResolution;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Rank 6 of PRD §9 (E4.5): a team space that allows no AI gets the design of
 * ranks 1 to 5, and the AI engine is never asked. One that names a provider
 * gets a first design that notes its gaps ({@link ValueGaps}); when there is
 * one, the engine of that provider is asked once about the gaps only (their
 * operation, path, name and schema, never a value), and the examples are
 * designed again with its answers the schema accepts. An engine that answers
 * nothing leaves the first design, the one without AI.
 */
final class AiGapFilling {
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
            .map(provider -> filled(provider, designer, contract, resolution))
            .orElseGet(() -> designer.design(contract, resolution));
   }

   private ExampleDesign filled(AiProvider provider, ExampleDesigner designer, RestContract contract,
         ValueResolution resolution) {
      ValueGaps gaps = new ValueGaps();
      ExampleDesign first = designer.design(contract, resolution.with(gaps));
      if (gaps.fields().isEmpty()) {
         return first;
      }
      return engine.fill(new AiQuestion(provider, gaps.fields().stream().map(AiGapFilling::asked).toList()))
            .map(answer -> designer.design(contract,
                  resolution.with(gaps.filled(ValueOrigin.suggestedBy(provider, answer.model()), answer.values()))))
            .orElse(first);
   }

   private static AskedField asked(ValueField gap) {
      return new AskedField(gap.operation().value(), gap.path().text(), gap.name(), gap.schema().description());
   }
}
