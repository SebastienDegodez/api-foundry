package io.github.qa.foundry.domain.teamcontext;

import java.util.Optional;
import java.util.regex.Pattern;

/**
 * The version a skill was read at (E4.1, §11 Audit): the commit its folder's
 * checkout is at, 40 or 64 hexadecimal characters; none when the folder is no
 * checkout. Cited by its first {@value #CITED} characters.
 */
public record SkillVersion(Optional<String> commit) {
   static final int CITED = 7;
   private static final Pattern COMMIT = Pattern.compile("[0-9a-f]{40}|[0-9a-f]{64}");
   private static final SkillVersion NONE = new SkillVersion(Optional.empty());

   public SkillVersion {
      commit = commit.filter(text -> COMMIT.matcher(text).matches());
   }

   /** The version of a folder that is no checkout. */
   public static SkillVersion none() {
      return NONE;
   }

   /** The version of this commit; none when it is not a commit's name. */
   public static SkillVersion atCommit(String commit) {
      return new SkillVersion(Optional.ofNullable(commit));
   }

   /** The commit as a citation names it: {@code a41f9c2}. */
   public Optional<String> cited() {
      return commit.map(text -> text.substring(0, CITED));
   }
}
