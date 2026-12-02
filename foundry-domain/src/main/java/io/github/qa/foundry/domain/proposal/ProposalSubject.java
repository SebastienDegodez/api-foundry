package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * What a proposal is about: the API, in its version, and the file-name stem.
 */
public record ProposalSubject(ApiIdentity api, FileStem fileStem) {
   ArchiveName archiveName() {
      return fileStem.archiveName();
   }
}
