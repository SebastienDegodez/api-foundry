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
    * The no-secret check of E1.10 on a team folder change, on the file, each list
    * item beside its key, and this pull request text: refused with
    * {@link DeliveryBlocked} when it holds any secret, a credential included.
    * Otherwise the check, which found nothing.
    */
   public CheckResult secretCheck(PullRequestText description) {
      return checked(ContentChecks.secretsInTeamFolder(files(), description));
   }

   /**
    * The no-secret check of E1.10 on the team's own test data, a dictionary a
    * person wrote (E5.3): refused with {@link DeliveryBlocked} when it holds a key
    * or token, or when this pull request text holds any secret; otherwise the
    * check, whose findings only flag a credential, for the reviewers to look at.
    */
   public CheckResult secretCheckOfTestData(PullRequestText description) {
      return checked(ContentChecks.secretsInTestData(files(), description));
   }

   private static CheckResult checked(List<CheckFinding> findings) {
      CheckResult check = new CheckResult(DeliveryCheck.NO_SECRET, findings);
      if (check.failed()) {
         throw new DeliveryBlocked(new CheckResults(List.of(check)));
      }
      return check;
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
