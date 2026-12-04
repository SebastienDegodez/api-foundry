package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.proposal.OriginKind;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * Every origin text design writes is read as its own kind by the confidence
 * score (E4.3, E4.6): no value Foundry produces falls back to the unknown kind
 * that weighs nothing.
 */
class ValueOriginKindTest {

   @Test
   void everyOriginDesignWritesIsReadAsItsKind() {
      AiProvider copilot = new AiProvider("copilot-cli");
      Map<ValueOrigin, OriginKind> expected = Map.ofEntries(Map.entry(ValueOrigin.contract(), OriginKind.CONTRACT),
            Map.entry(ValueOrigin.dictionary("pastry-names.csv"), OriginKind.DICTIONARY),
            Map.entry(ValueOrigin.memory("customers.yaml"), OriginKind.MEMORY),
            Map.entry(ValueOrigin.setBy(ExampleLabel.of(Technique.BOUNDARY_VALUES)), OriginKind.TECHNIQUE),
            Map.entry(ValueOrigin.setBy(ExampleLabel.of(Technique.NOMINAL)), OriginKind.TECHNIQUE),
            Map.entry(ValueOrigin.microcksExpression(), OriginKind.EXPRESSION),
            Map.entry(ValueOrigin.suggestedBy(copilot, "gpt-4.1"), OriginKind.AI),
            Map.entry(ValueOrigin.suggestedBy(copilot, "gpt-4.1", "payments-iban-rules@a41f9c2"), OriginKind.AI_SKILL),
            Map.entry(ValueOrigin.generatedBy(new AlgorithmRef("generators.format", 1)), OriginKind.GENERATOR),
            Map.entry(ValueOrigin.gherkin(ScenarioReference.of("features/pastry.feature", "order")),
                  OriginKind.GHERKIN),
            Map.entry(ValueOrigin.dispatchKey(), OriginKind.DISPATCH),
            Map.entry(ValueOrigin.observed(), OriginKind.TRAFFIC), Map.entry(ValueOrigin.masked(), OriginKind.MASKED));

      expected.forEach((origin, kind) -> assertEquals(kind, OriginKind.of(origin.source()), origin.source()));
   }
}
