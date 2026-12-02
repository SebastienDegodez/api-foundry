package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.BranchName;

/**
 * What a proposal delivers: its subject, and its deliverables, its files with
 * the coverage report the person deciding sees.
 */
public record ProposedContent(ProposalSubject subject, Deliverables deliverables) {
   public ProposedContent(ProposalSubject subject, ProposedFiles files, CoverageReport report) {
      this(subject, new Deliverables(files, report));
   }

   public ProposedFiles files() {
      return deliverables.files();
   }

   /** What the submission could not cover (E1.2, E5.2). */
   public CoverageReport report() {
      return deliverables.report();
   }

   /** The same subject and report, delivering these files instead. */
   ProposedContent delivering(ProposedFiles files) {
      return new ProposedContent(subject, new Deliverables(files, report()));
   }

   BranchName deliveryBranch(ProposalId proposal) {
      return subject.deliveryBranch(proposal);
   }

   ArchiveName archiveName() {
      return subject.archiveName();
   }
}
