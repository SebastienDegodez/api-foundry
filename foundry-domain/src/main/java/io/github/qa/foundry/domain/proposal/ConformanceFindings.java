package io.github.qa.foundry.domain.proposal;

import java.util.List;
import java.util.stream.Stream;

/**
 * What the contract says of an edited value (E5.5): one finding per broken
 * constraint; none when the value conforms.
 */
public record ConformanceFindings(List<ConformanceFinding> findings) {
   public ConformanceFindings {
      findings = List.copyOf(findings);
   }

   /** The findings of a value that conforms: none. */
   public static ConformanceFindings none() {
      return new ConformanceFindings(List.of());
   }

   /** Whether the value conforms to the contract: nothing found. */
   public boolean conforms() {
      return findings.isEmpty();
   }

   /**
    * Refuses a correction at that path with {@link CorrectedValueOutOfContract}
    * unless the value conforms.
    */
   void requireConforming(CorrectedPath path) {
      if (!conforms()) {
         throw new CorrectedValueOutOfContract(path.text(), this);
      }
   }

   public Stream<ConformanceFinding> stream() {
      return findings.stream();
   }
}
