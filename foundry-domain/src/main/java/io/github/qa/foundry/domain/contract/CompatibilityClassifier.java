package io.github.qa.foundry.domain.contract;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;
import java.util.stream.Stream;

/**
 * {@code diff.classifier v1} (E1.14, E1.12, PRD §8): compares the shape of a
 * contract with the shape of the contract proposed to replace it and classifies
 * every difference, breaking, compatible or risky for clients. A fact of the
 * current shape the proposed one no longer holds is removed, a new fact added.
 * An operation, a response, a parameter or a property removed or added holds
 * the facts under it: they are not listed again, and the verdict of the change
 * is the worst of its own and of its required flag (a property added as
 * required to a request breaks its clients). The changes that may hold one are
 * looked up by place ({@link ChangeIndex}), so a large contract is classified
 * in time proportional to its changes. Pure and deterministic.
 */
public final class CompatibilityClassifier {
   /** The algorithm and its version, as every classification cites it. */
   public static final AlgorithmRef ALGORITHM = new AlgorithmRef("diff.classifier", 1);

   public CompatibilityReport classify(ContractShape current, ContractShape proposed) {
      ShapeFacts before = new ImplicitAlternatives(proposed.facts()).aligned(current.facts());
      ShapeFacts after = new ImplicitAlternatives(current.facts()).aligned(proposed.facts());
      List<ContractChange> changes = Stream.concat(changes(before.missingFrom(after), ChangeSign.REMOVED),
            changes(after.missingFrom(before), ChangeSign.ADDED)).toList();
      ChangeIndex index = ChangeIndex.of(changes);
      return new CompatibilityReport(new ClassifiedChanges(changes.stream().filter(change -> !index.held(change))
            .map(change -> new ClassifiedChange(change, index.verdict(change))).toList()), current.version());
   }

   private static Stream<ContractChange> changes(List<ShapeFact> facts, ChangeSign sign) {
      return facts.stream().filter(fact -> fact.facet().kind().compared()).map(fact -> new ContractChange(fact, sign));
   }
}
