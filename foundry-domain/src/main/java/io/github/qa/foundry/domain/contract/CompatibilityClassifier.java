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
 * is the worst of its own and of the facts at its own place (a property added
 * as required to a request breaks its clients). Pure and deterministic.
 */
public final class CompatibilityClassifier {
   /** The algorithm and its version, as every classification cites it. */
   public static final AlgorithmRef ALGORITHM = new AlgorithmRef("diff.classifier", 1);

   public CompatibilityReport classify(ContractShape current, ContractShape proposed) {
      List<ContractChange> changes = Stream
            .concat(changes(current.facts().missingFrom(proposed.facts()), ChangeSign.REMOVED),
                  changes(proposed.facts().missingFrom(current.facts()), ChangeSign.ADDED))
            .toList();
      return new CompatibilityReport(new ClassifiedChanges(
            changes.stream().filter(change -> changes.stream().noneMatch(holder -> holder.holds(change)))
                  .map(change -> classified(change, changes)).toList()),
            current.version());
   }

   private static Stream<ContractChange> changes(List<ShapeFact> facts, ChangeSign sign) {
      return facts.stream().map(fact -> new ContractChange(fact, sign));
   }

   private static ClassifiedChange classified(ContractChange change, List<ContractChange> changes) {
      return new ClassifiedChange(change, changes.stream().filter(change::holds).filter(change::beside)
            .map(ContractChange::verdict).reduce(change.verdict(), ChangeVerdict::worst));
   }
}
