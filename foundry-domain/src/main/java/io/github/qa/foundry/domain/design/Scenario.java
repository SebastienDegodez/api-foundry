package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;

/**
 * A scenario of a feature file as Test design reads it (E1.3): its heading, its
 * reference, its name and the operation its {@code @operation:VERB_/path} tag
 * names if any, and its outline, its step texts (its background's apart) and
 * the rows of its {@code Examples} tables.
 */
public record Scenario(ScenarioHeading heading, ScenarioOutline outline) {
   private static final String OPERATION_TAG = "@operation:";

   public Scenario(ScenarioReference reference, String name, Optional<OperationKey> taggedOperation, List<String> steps,
         ScenarioRows rows) {
      this(reference, name, taggedOperation, new ScenarioSteps(List.of(), steps), rows);
   }

   public Scenario(ScenarioReference reference, String name, Optional<OperationKey> taggedOperation,
         ScenarioSteps steps, ScenarioRows rows) {
      this(new ScenarioHeading(new ScenarioTitle(reference, name), taggedOperation), new ScenarioOutline(steps, rows));
   }

   /**
    * The scenario of this name in this feature, with its tags as written
    * ({@code @operation:GET_/pastry/{name}}), its steps and its rows.
    */
   public static Scenario of(String feature, String name, List<String> tags, List<String> steps, ScenarioRows rows) {
      return of(feature, name, tags, new ScenarioSteps(List.of(), steps), rows);
   }

   /**
    * The scenario of this name in this feature, with its tags, the steps of the
    * background it inherits apart from its own, and its rows.
    */
   public static Scenario of(String feature, String name, List<String> tags, ScenarioSteps steps, ScenarioRows rows) {
      return new Scenario(ScenarioReference.of(feature, name), name, operationTag(tags), steps, rows);
   }

   public ScenarioReference reference() {
      return heading.reference();
   }

   /** The operation its {@code @operation:} tag names, if any. */
   public Optional<OperationKey> taggedOperation() {
      return heading.taggedOperation();
   }

   /**
    * Its own steps, without those of its background: what links it to an operation
    * (E1.3).
    */
   public List<String> steps() {
      return outline.steps().own();
   }

   /**
    * The steps it runs: those of its background (the feature's, then its rule's),
    * then its own (E3.1).
    */
   public List<String> run() {
      return outline.steps().run();
   }

   public ScenarioRows rows() {
      return outline.rows();
   }

   /**
    * The first {@code @operation:} tag: its verb and path, joined by {@code _}.
    */
   private static Optional<OperationKey> operationTag(List<String> tags) {
      return tags.stream().filter(tag -> tag.startsWith(OPERATION_TAG))
            .map(tag -> tag.substring(OPERATION_TAG.length()).replaceFirst("_", " ")).map(OperationKey::new)
            .findFirst();
   }
}
