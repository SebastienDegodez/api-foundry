package io.github.qa.foundry.domain.proposal;

/** What a check found in a file: its reason and where (E1.10). */
public record CheckFinding(FindingReason reason, FindingTarget target) {
   public CheckFinding(FindingReason reason, String path, String detail) {
      this(reason, new FindingTarget(path, detail));
   }

   public String path() {
      return target.path();
   }

   public String detail() {
      return target.detail();
   }
}
