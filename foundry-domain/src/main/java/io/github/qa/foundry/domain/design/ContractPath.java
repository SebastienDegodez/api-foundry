package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.GitNames;
import io.github.qa.foundry.domain.shared.RepositoryLocationInvalid;

/**
 * The path of a contract file from its repository's root ({@code openapi.yaml},
 * {@code contracts/order-api.yaml}): segments of git names, so it never leaves
 * the repository; refused with {@link RepositoryLocationInvalid} otherwise
 * (E1.1).
 */
public record ContractPath(String value) {
   public ContractPath {
      GitNames.segments(value, 1);
   }
}
