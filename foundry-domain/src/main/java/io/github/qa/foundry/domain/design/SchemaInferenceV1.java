package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;

/**
 * {@code schema.inference v1} (PRD §8): the schema of the bodies observed at
 * one place, the request bodies of an operation or its response bodies of one
 * status. A property present in every object observed at its place is required,
 * optional otherwise, with its counts; the elements of every array are one
 * place, {@code items}; a place observed with two types or more, {@code null}
 * aside, is a conflict, flagged with each type and its count and never decided;
 * a masked value proves a presence, never a type. At most {@value #BODIES}
 * bodies per place are read, within the budget of the consolidation; an
 * unreadable body is not read.
 */
public final class SchemaInferenceV1 {
   public static final AlgorithmRef REFERENCE = new AlgorithmRef("schema.inference", 1);
   static final int BODIES = 200;

   private SchemaInferenceV1() {
   }

   static SchemaTally inferred(List<ObservedBody> bodies, InferenceBudget budget) {
      SchemaTally root = new SchemaTally();
      budget.omit(Omission.BODY, Math.max(0, bodies.size() - BODIES));
      bodies.stream().limit(BODIES).filter(body -> budget.read(body.content())).forEach(body -> body.inferred()
            .ifPresentOrElse(value -> root.add(value, budget), () -> budget.omit(Omission.UNREADABLE, 1)));
      return root;
   }
}
