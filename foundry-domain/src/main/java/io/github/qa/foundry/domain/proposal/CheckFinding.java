package io.github.qa.foundry.domain.proposal;

/** What a check found in a document: its reason and where (E1.10). */
public record CheckFinding(FindingReason reason, FindingTarget target) {
   public CheckFinding(FindingReason reason, String path, String detail) {
      this(reason, new FindingTarget(new DocumentPath(path), new FindingDetail(detail)));
   }

   public String path() {
      return target.path().value();
   }

   public String detail() {
      return target.detail().value();
   }
}
