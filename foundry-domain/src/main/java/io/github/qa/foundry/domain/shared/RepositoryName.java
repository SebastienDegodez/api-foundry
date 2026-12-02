package io.github.qa.foundry.domain.shared;

/**
 * A git repository, {@code owner/name} ({@code payments/order-api}); Azure
 * DevOps adds its project, {@code organisation/project/name}. Shared kernel.
 * Refused with {@link RepositoryLocationInvalid} unless it is at least two
 * segments of git names ({@link GitNames}).
 */
public record RepositoryName(String value) {
   public RepositoryName {
      GitNames.segments(value, 2);
   }
}
