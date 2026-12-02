package io.github.qa.foundry.domain.shared;

/**
 * A branch of a git repository ({@code main}, {@code foundry/order-api-1.3}).
 * Shared kernel. Refused with {@link RepositoryLocationInvalid} unless it is
 * segments of git names ({@link GitNames}).
 */
public record BranchName(String value) {
   public BranchName {
      GitNames.segments(value, 1);
   }
}
