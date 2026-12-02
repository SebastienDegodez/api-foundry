package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * The files of a pull request's one commit (E1.5, E5.3), and the files its base
 * must hold as they were when the change was computed: none for an approved
 * snapshot, the revised file for a team folder change.
 */
public record CommitFiles(ProposedFiles files, List<BaseFile> expected) {
   public CommitFiles {
      expected = List.copyOf(expected);
   }

   /** Files written whatever the base holds. */
   public static CommitFiles of(ProposedFiles files) {
      return new CommitFiles(files, List.of());
   }
}
