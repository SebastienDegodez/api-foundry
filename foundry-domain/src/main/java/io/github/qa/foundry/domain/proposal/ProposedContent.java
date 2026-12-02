package io.github.qa.foundry.domain.proposal;

/**
 * What a proposal delivers: its subject and its files, with the coverage report
 * the person deciding sees.
 */
public record ProposedContent(ProposalSubject subject, ProposedFiles files, CoverageReport report) {
   ArchiveName archiveName() {
      return subject.archiveName();
   }
}
