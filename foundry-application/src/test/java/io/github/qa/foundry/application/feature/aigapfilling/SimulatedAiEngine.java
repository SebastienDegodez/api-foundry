package io.github.qa.foundry.application.feature.aigapfilling;

import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.AskedField;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.application.design.port.EngineConnection;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.EnabledSpaces;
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
public final class SimulatedAiEngine implements AiEngine {
   private final List<EnabledEngine> engines = new ArrayList<>();
   private final Map<String, String> proposals = new HashMap<>();
   private final Map<String, String> citations = new HashMap<>();
   private final List<AiQuestion> questions = new ArrayList<>();
   private final List<AiProvider> silent = new ArrayList<>();

   /** The instance enables this provider and model for every team space. */
   public void enable(AiProvider provider, String model) {
      enable(provider, model, EnabledSpaces.every());
   }

   /** The instance enables this provider and model for these team spaces. */
   public void enable(AiProvider provider, String model, EnabledSpaces spaces) {
      engines.add(new EnabledEngine(provider, model, spaces, new EngineConnection(provider.identifier(), "")));
   }

   /** Asked about a field of this name, the engine proposes this JSON value. */
   public void proposes(String field, String json) {
      proposals.put(field, json);
   }

   /**
    * Asked about a field of this name, the engine proposes this JSON value and
    * says it applied the skill of this name (E4.1).
    */
   public void proposes(String field, String json, String skill) {
      proposals.put(field, json);
      citations.put(field, skill);
   }

   /** The engine of this provider answers nothing, as a failure or a timeout. */
   public void silences(AiProvider provider) {
      silent.add(provider);
   }

   /** Every question the engine was asked, in order. */
   public List<AiQuestion> questions() {
      return List.copyOf(questions);
   }

   @Override
   public List<EnabledEngine> enabled() {
      return List.copyOf(engines);
   }

   @Override
   public Optional<AiAnswer> fill(AiQuestion question) {
      questions.add(question);
      return engines.stream().filter(engine -> engine.provider().equals(question.provider()))
            .filter(engine -> !silent.contains(engine.provider())).findFirst()
            .map(engine -> new AiAnswer(engine.model(), question.fields().stream().map(this::proposal).toList(),
                  question.fields().stream().map(field -> Optional.ofNullable(citations.get(field.name()))).toList()));
   }

   private Optional<String> proposal(AskedField field) {
      return Optional.ofNullable(proposals.get(field.name()));
   }
}
