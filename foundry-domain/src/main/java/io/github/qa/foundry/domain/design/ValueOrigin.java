package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.AlgorithmRef;

/**
 * Where a value came from (E1.8): its rank in PRD §9 and its source as text,
 * {@code contract}, the team dictionary that gave it
 * ({@code dictionary pastry-names.csv}), the promoted memory file that gave it
 * ({@code memory customers.yaml}), the versioned algorithm that generated it
 * ({@code generators.format v1}, E1.12), or the technique that set it on the
 * field it varies ({@code technique boundary.values v1}, E1.2), or the AI that
 * filled a gap ({@code ai copilot-cli gpt-4.1}, E4.5), naming the skill it
 * applied ({@code ai copilot-cli gpt-4.1 skill payments-iban-rules@a41f9c2},
 * E4.1), or the observed call it was copied from ({@code traffic}, or
 * {@code traffic masked} for a masked value left to complete, E2.3, E2.15).
 */
public record ValueOrigin(ValueRank rank, String source) {
   private static final ValueOrigin CONTRACT = new ValueOrigin(ValueRank.CONTRACT, "contract");
   private static final ValueOrigin MICROCKS_EXPRESSION = new ValueOrigin(ValueRank.TECHNIQUE, "microcks expression");
   private static final ValueOrigin DISPATCH_KEY = new ValueOrigin(ValueRank.GENERATORS, "dispatch key");
   private static final ValueOrigin OBSERVED = new ValueOrigin(ValueRank.TECHNIQUE, "traffic");
   private static final ValueOrigin MASKED = new ValueOrigin(ValueRank.TECHNIQUE, "traffic masked");

   /** A value the contract declares. */
   public static ValueOrigin contract() {
      return CONTRACT;
   }

   /** A value a team dictionary of rank 3 gave: {@code dictionary <file>}. */
   public static ValueOrigin dictionary(String file) {
      return new ValueOrigin(ValueRank.DICTIONARY, "dictionary " + file);
   }

   /**
    * A value the promoted memory of rank 4 gave: {@code memory <file>}, a file of
    * {@code .foundry/memory/} (E4.2).
    */
   public static ValueOrigin memory(String file) {
      return new ValueOrigin(ValueRank.MEMORY, "memory " + file);
   }

   /**
    * The value a technique sets on the field it varies:
    * {@code technique <algorithm> v<version>}, or {@code technique <code>} for a
    * technique without algorithm.
    */
   static ValueOrigin setBy(ExampleLabel label) {
      return new ValueOrigin(ValueRank.TECHNIQUE,
            "technique " + label.algorithm().map(AlgorithmRef::text).orElseGet(() -> label.technique().text()));
   }

   /**
    * A Microcks expression written in place of a field that changes at every
    * observed call ({@code {{ uuid() }}}): Microcks evaluates it each time it
    * serves the example (E2.14). It is no rank of PRD §9: like a technique's
    * value, it is set on the field, not resolved.
    */
   static ValueOrigin microcksExpression() {
      return MICROCKS_EXPRESSION;
   }

   /**
    * A value the AI of rank 6 proposed for a gap: {@code ai <provider> <model>}
    * (E4.5, §11 Audit).
    */
   public static ValueOrigin suggestedBy(AiProvider provider, String model) {
      return new ValueOrigin(ValueRank.AI, "ai " + provider.identifier() + " " + model);
   }

   /**
    * A value the AI of rank 6 proposed for a gap by applying a skill of the
    * company or of the team: {@code ai <provider> <model> skill <citation>}, the
    * citation {@code <name>@<commit>} (E4.1, §11 Audit).
    */
   public static ValueOrigin suggestedBy(AiProvider provider, String model, String skill) {
      return new ValueOrigin(ValueRank.AI, suggestedBy(provider, model).source() + " skill " + skill);
   }

   /**
    * The value the Gherkin of rank 2 gave: {@code gherkin <scenario reference>}
    * (E1.3).
    */
   static ValueOrigin gherkin(ScenarioReference scenario) {
      return new ValueOrigin(ValueRank.GHERKIN, "gherkin " + scenario.text());
   }

   /**
    * A path parameter numbered so that each example of an operation has its own
    * dispatch key: {@code dispatch key} (E1.12).
    */
   static ValueOrigin dispatchKey() {
      return DISPATCH_KEY;
   }

   /**
    * A value copied from an observed call, as the sender sent it: {@code traffic}
    * (E2.3, E2.16). Like a technique's value it is set, not resolved: no rank of
    * PRD §9 gave it.
    */
   static ValueOrigin observed() {
      return OBSERVED;
   }

   /**
    * A body value the sender masked and no rank of PRD §9 replaced, kept as
    * received for a person to complete: {@code traffic masked} (E2.15).
    */
   static ValueOrigin masked() {
      return MASKED;
   }

   /** A value a deterministic generator of rank 5 produced. */
   public static ValueOrigin generatedBy(AlgorithmRef algorithm) {
      return new ValueOrigin(ValueRank.GENERATORS, algorithm.text());
   }
}
