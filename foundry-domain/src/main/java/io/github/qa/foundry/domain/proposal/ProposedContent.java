package io.github.qa.foundry.domain.proposal;

/** What a proposal delivers: its subject and its files. */
public record ProposedContent(ProposalSubject subject, ProposedFiles files) {
   ArchiveName archiveName() {
      return subject.archiveName();
   }
}
