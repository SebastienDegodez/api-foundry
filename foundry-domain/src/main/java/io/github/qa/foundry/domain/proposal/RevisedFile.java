package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.BranchName;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.HexFormat;
import java.util.List;

/**
 * A file of the team folder revised by an edit, at its repository path (E5.3):
 * what the pull request of a team folder change carries. A revision that
 * changes nothing is refused with {@link TeamFolderUnchanged}.
 */
public record RevisedFile(DocumentPath path, FileRevision revision) {
   private static final int HASH_DIGITS = 8;

   public RevisedFile {
      if (revision.changesNothing()) {
         throw new TeamFolderUnchanged(path);
      }
   }

   /** The one file of the pull request: the revised text at its path. */
   public ProposedFiles files() {
      return new ProposedFiles(List.of(new ProposedFile(path.value(), revision.revised().value())));
   }

   /**
    * The commit of the pull request: the revised text at its path, on a base that
    * must still hold the current text there.
    */
   public CommitFiles commit() {
      return new CommitFiles(files(), List.of(new BaseFile(path.value(), BlobId.of(revision.current().value()))));
   }

   /**
    * {@code foundry/<file-name stem>-<first eight hexadecimal digits of the
    * SHA-256 of the revised text>}: the same edit always names the same branch, so
    * it opens one pull request at most (E1.5).
    */
   public BranchName branch() {
      String fileName = path.value().substring(path.value().lastIndexOf('/') + 1);
      String stem = fileName.replaceFirst("\\.[^.]*$", "").replaceAll("[^A-Za-z0-9_-]+", "-");
      return new BranchName("foundry/" + stem + "-" + digest().substring(0, HASH_DIGITS));
   }

   private String digest() {
      try {
         return HexFormat.of().formatHex(MessageDigest.getInstance("SHA-256")
               .digest(revision.revised().value().getBytes(StandardCharsets.UTF_8)));
      } catch (NoSuchAlgorithmException everyJavaPlatformHasIt) {
         throw new IllegalStateException(everyJavaPlatformHasIt);
      }
   }
}
