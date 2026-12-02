package io.github.qa.foundry.domain.proposal;

import java.util.Objects;

/**
 * The body of a pull request, empty when none is given, at most 65,536
 * characters as GitHub accepts ({@link PullRequestBodyTooLong}).
 */
public record PullRequestBody(String value) {
   public static final int LIMIT = 65_536;

   public PullRequestBody {
      value = Objects.requireNonNullElse(value, "");
      if (value.length() > LIMIT) {
         throw new PullRequestBodyTooLong(LIMIT);
      }
   }
}
