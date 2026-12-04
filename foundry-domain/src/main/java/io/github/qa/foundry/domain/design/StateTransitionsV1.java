package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;
import java.util.stream.Stream;

/**
 * {@code state.transitions v1} (PRD §8, E3.5): the lifecycles of a contract.
 * Each state field ({@link StateField}) of the success bodies is one lifecycle,
 * at most {@value #MOST_LIFECYCLES} (the others counted {@code lifecycle}),
 * read on at most {@value #MOST_OPERATIONS} operations that hold it: its
 * starts, an operation other than {@code GET} without path parameter answering
 * a state, and the transitions its examples describe along the links of the
 * {@link LinkedContract} ({@link TransitionFinder}; a lifecycle whose examples
 * were not all compared counted {@code pair}). Pure and deterministic.
 */
public final class StateTransitionsV1 {
   public static final AlgorithmRef ALGORITHM = new AlgorithmRef("state.transitions", 1);
   static final int MOST_LIFECYCLES = 5;
   static final int MOST_OPERATIONS = 50;
   private static final String LIFECYCLE = "lifecycle";
   private static final String PAIR = "pair";
   private static final String READ = "GET ";

   public Lifecycles lifecycles(LinkedContract contract) {
      List<StateField> fields = contract.operations().operations().stream()
            .flatMap(operation -> operation.fields().stream()).filter(field -> StateField.names(field.name()))
            .distinct().map(StateField::new).toList();
      List<TransitionFinder> finders = fields.stream().limit(MOST_LIFECYCLES).map(TransitionFinder::new).toList();
      List<Lifecycle> lifecycles = finders.stream().map(finder -> lifecycle(contract, finder)).toList();
      return new Lifecycles(lifecycles,
            new WorkflowOmissions(List.of(new WorkflowOmission(LIFECYCLE, fields.size() - finders.size()),
                  new WorkflowOmission(PAIR, (int) finders.stream().filter(TransitionFinder::bounded).count()))));
   }

   private static Lifecycle lifecycle(LinkedContract contract, TransitionFinder finder) {
      StateField field = finder.field();
      List<WorkflowOperation> operations = contract.operations().operations().stream().filter(field::heldBy)
            .limit(MOST_OPERATIONS).toList();
      return new Lifecycle(field, new LifecycleGraph(
            new LifecycleStarts(operations.stream().filter(StateTransitionsV1::creates)
                  .flatMap(operation -> starts(field, operation)).toList()),
            new DescribedTransitions(
                  operations.stream().flatMap(producer -> finder.from(producer, operations, contract)).toList())));
   }

   private static Stream<LifecycleStart> starts(StateField field, WorkflowOperation operation) {
      return operation.examples().stream().flatMap(example -> field.stateOf(example).stream())
            .map(state -> new LifecycleStart(state, operation));
   }

   /** Whether it creates a resource: not a {@code GET}, no path parameter. */
   private static boolean creates(WorkflowOperation operation) {
      return !operation.key().value().startsWith(READ)
            && operation.parameters().stream().noneMatch(parameter -> parameter.place() == ParameterPlace.PATH);
   }
}
