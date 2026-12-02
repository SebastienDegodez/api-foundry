package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.BranchName;

/** The file-name stem of what a proposal delivers: {@code api-pastry-2.0}. */
public record FileStem(String value) {
   /**
    * The branch a pull request of these files is opened from,
    * {@code foundry/<file-name stem>-<proposal>}
    * ({@code foundry/order-api-1.3-7f3a9c2e}, E1.5): one per proposal, and always
    * a git name, whatever the stem holds (a character git refuses becomes
    * {@code -}, {@code ..} becomes {@code .}, a leading {@code .} is dropped).
    */
   BranchName deliveryBranch(ProposalId proposal) {
      String stem = value.replaceAll("[^A-Za-z0-9._-]+", "-").replaceAll("\\.{2,}", ".").replaceAll("^\\.+", "");
      return new BranchName("foundry/" + stem + "-" + proposal.shortForm());
   }

   /** {@code <file-name stem>-examples.zip}. */
   ArchiveName archiveName() {
      return new ArchiveName(value + "-examples.zip");
   }
}
