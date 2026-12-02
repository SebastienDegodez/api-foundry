package io.github.qa.foundry.domain.proposal;

/**
 * What a proposal delivers: its subject and its files, with the coverage report
 * the person deciding sees.
 */
public record ProposedContent(ProposalSubject subject, ProposedFiles files, CoverageReport report) {
   /** Content that covers everything it was asked. */
   public ProposedContent(ProposalSubject subject, ProposedFiles files) {
      this(subject, files, CoverageReport.none());
   }

   ArchiveName archiveName() {
      return subject.archiveName();
   }
}
