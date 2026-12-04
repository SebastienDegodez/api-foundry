package io.github.qa.foundry.application.feature.aigapfilling;

import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.AskedField;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.domain.shared.AiProvider;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * The AI engine of the acceptance tests, simulated at the port (no provider is
 * ever run): the instance enables one provider with its model; asked about a
 * gap, it proposes the value the scenario scripts for the field of that name,
 * and records every question so that a scenario can tell no call was made. The
 * Copilot CLI adapter is proven on a scripted executable by
 * CopilotCliEngineTest and end to end by AiGapFillingWalkingSkeletonIT.
 */
final class SimulatedAiEngine implements AiEngine {
   private final List<EnabledEngine> engines = new ArrayList<>();
   private final Map<String, String> proposals = new HashMap<>();
   private final List<AiQuestion> questions = new ArrayList<>();

   void enable(AiProvider provider, String model) {
      engines.add(new EnabledEngine(provider, model));
   }

   void proposes(String field, String json) {
      proposals.put(field, json);
   }

   List<AiQuestion> questions() {
      return List.copyOf(questions);
   }

   @Override
   public List<EnabledEngine> enabled() {
      return List.copyOf(engines);
   }

   @Override
   public Optional<AiAnswer> fill(AiQuestion question) {
      questions.add(question);
      return engines.stream().filter(engine -> engine.provider().equals(question.provider())).findFirst()
            .map(engine -> new AiAnswer(engine.model(), question.fields().stream().map(this::proposal).toList()));
   }

   private Optional<String> proposal(AskedField field) {
      return Optional.ofNullable(proposals.get(field.name()));
   }
}
