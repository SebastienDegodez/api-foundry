package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.BranchName;

/** The file-name stem of what a proposal delivers: {@code api-pastry-2.0}. */
public record FileStem(String value) {
   /**
    * The branch a pull request of these files is opened from,
    * {@code foundry/<file-name stem>} ({@code foundry/order-api-1.3}, E1.5).
    */
   BranchName deliveryBranch() {
      return new BranchName("foundry/" + value);
   }

   /** {@code <file-name stem>-examples.zip}. */
   ArchiveName archiveName() {
      return new ArchiveName(value + "-examples.zip");
   }
}
