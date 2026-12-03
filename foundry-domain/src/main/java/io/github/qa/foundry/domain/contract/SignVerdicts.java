package io.github.qa.foundry.domain.contract;

/**
 * The verdict of {@code diff.classifier v1} for a fact that is removed and for
 * one that is added, in one flow (E1.14).
 */
public record SignVerdicts(ChangeVerdict removed, ChangeVerdict added) {
   public ChangeVerdict of(ChangeSign sign) {
      if (sign == ChangeSign.REMOVED) {
         return removed;
      }
      return added;
   }
}
