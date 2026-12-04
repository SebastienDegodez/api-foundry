package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * Finds the transitions the named examples of one lifecycle describe (E3.5): an
 * operation whose success body holds the state field links to an operation
 * other than {@code GET} that holds it too; an example of the target describes
 * the transition from the state an example of the producer answers to the state
 * it answers itself when, for every parameter of the link written
 * {@code $response.body#<pointer>}, it takes the value the producer's example
 * answers there, and the states differ. A link without such a parameter
 * describes nothing. At most {@value #MOST_PAIRS} pairs of examples compared.
 */
final class TransitionFinder {
   static final int MOST_PAIRS = 10_000;
   private static final String BODY = "$response.body#";
   private static final String READ = "GET ";

   private final StateField field;
   private final SearchBudget budget = new SearchBudget(MOST_PAIRS);

   TransitionFinder(StateField field) {
      this.field = field;
   }

   /** The transitions described from that producer to these operations. */
   Stream<DescribedTransition> from(WorkflowOperation producer, List<WorkflowOperation> operations,
         LinkedContract contract) {
      return contract.links(producer).takeWhile(link -> !budget.exhausted()).map(TracedLink::link).flatMap(
            link -> operations.stream().takeWhile(target -> !budget.exhausted()).filter(TransitionFinder::changes)
                  .filter(target -> target.targetedBy(link)).flatMap(target -> pairs(link, producer, target)));
   }

   StateField field() {
      return field;
   }

   /** Whether a bound stopped the comparison of examples. */
   boolean bounded() {
      return budget.exhausted();
   }

   private Stream<DescribedTransition> pairs(ContractLink link, WorkflowOperation producer, WorkflowOperation target) {
      return producer.examples().stream().takeWhile(before -> !budget.exhausted())
            .flatMap(before -> target.examples().stream().takeWhile(after -> budget.spend())
                  .flatMap(after -> transition(link, before, after).stream()))
            .map(transition -> new DescribedTransition(transition, target));
   }

   private Optional<StateTransition> transition(ContractLink link, NamedExample before, NamedExample after) {
      return field.stateOf(before)
            .flatMap(
                  from -> field.stateOf(after).filter(to -> !to.equals(from)).map(to -> new StateTransition(from, to)))
            .filter(transition -> agree(link, before, after));
   }

   /**
    * Whether the target's example takes, at each parameter the link reads in the
    * body, the value the producer's example answers there; at least one.
    */
   private static boolean agree(ContractLink link, NamedExample before, NamedExample after) {
      List<LinkParameter> read = link.parameters().stream().filter(parameter -> parameter.expression().startsWith(BODY))
            .toList();
      return !read.isEmpty() && read.stream()
            .allMatch(parameter -> Optional
                  .ofNullable(before.scalars().body().get(parameter.expression().substring(BODY.length())))
                  .filter(value -> value.equals(after.scalars().parameters().get(name(parameter)))).isPresent());
   }

   /** {@code orderId} for {@code orderId} and {@code path.orderId}. */
   private static String name(LinkParameter parameter) {
      return parameter.name().substring(parameter.name().indexOf('.') + 1);
   }

   private static boolean changes(WorkflowOperation operation) {
      return !operation.key().value().startsWith(READ);
   }
}
