package io.github.qa.foundry.infrastructure.skills;

import io.github.qa.foundry.domain.teamcontext.SkillVersion;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.LinkOption;
import java.nio.file.Path;
import java.util.Optional;
import java.util.regex.Pattern;

/**
 * The commit a folder's git checkout is at (E4.1), read from its {@code .git}
 * directory without running git: {@code HEAD}, then the loose ref it names or
 * its line in {@code packed-refs}, or a detached {@code HEAD}. Each file is
 * read as untrusted ({@link BoundedFile}): {@code HEAD} and a loose ref at most
 * {@value #LARGEST_REF} bytes, {@code packed-refs} at most
 * {@value #LARGEST_PACKED} bytes; a ref name is {@code refs/} then letters,
 * digits, {@code .}, {@code _}, {@code /} and {@code -}, without {@code ..},
 * and its folder stays in {@code .git}. A folder that is no checkout, a
 * {@code .git} file (a linked worktree) or anything unreadable gives no commit.
 */
final class GitCheckout {
   static final int LARGEST_REF = 1024;
   static final int LARGEST_PACKED = 1024 * 1024;
   private static final String REF_PREFIX = "ref: ";
   private static final Pattern REF = Pattern.compile("refs/[A-Za-z0-9._/-]{1,200}");

   private GitCheckout() {
   }

   static SkillVersion headOf(Path folder) {
      Path git = folder.resolve(".git");
      if (!Files.isDirectory(git, LinkOption.NOFOLLOW_LINKS)) {
         return SkillVersion.none();
      }
      return BoundedFile.text(git.resolve("HEAD"), LARGEST_REF).map(String::strip).flatMap(head -> commitOf(git, head))
            .map(SkillVersion::atCommit).orElseGet(SkillVersion::none);
   }

   private static Optional<String> commitOf(Path git, String head) {
      if (!head.startsWith(REF_PREFIX)) {
         return Optional.of(head);
      }
      String ref = head.substring(REF_PREFIX.length()).strip();
      if (!REF.matcher(ref).matches() || ref.contains("..") || ref.contains("//")) {
         return Optional.empty();
      }
      return loose(git, ref).or(() -> packed(git, ref));
   }

   private static Optional<String> loose(Path git, String ref) {
      Path file = git.resolve(ref);
      if (!inside(git, file)) {
         return Optional.empty();
      }
      return BoundedFile.text(file, LARGEST_REF).map(String::strip);
   }

   private static Optional<String> packed(Path git, String ref) {
      return BoundedFile.text(git.resolve("packed-refs"), LARGEST_PACKED).flatMap(packed -> packed.lines()
            .filter(line -> line.endsWith(" " + ref)).map(line -> line.substring(0, line.indexOf(' '))).findFirst());
   }

   private static boolean inside(Path git, Path file) {
      try {
         return Files.isDirectory(file.getParent()) && file.getParent().toRealPath().startsWith(git.toRealPath());
      } catch (IOException unreadable) {
         return false;
      }
   }
}
