package io.github.qa.foundry.domain.proposal;

import java.util.List;

/** What a proposal delivers: its subject and its files, in submission order. */
public record ProposedContent(ProposalSubject subject, List<ProposedFile> files) {
   public ProposedContent {
      files = List.copyOf(files);
   }
}
