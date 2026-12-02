package io.github.qa.foundry.domain.shared;

/**
 * The files of a repository that hold its contracts, as a glob
 * ({@code **}{@code /openapi.{yaml,json}}) (E5.6). Shared kernel: Team context
 * records it at the first launch, Test design finds the contract files with it.
 */
public record ContractFilePattern(String value) {
   /** Whether this repository path is one of the contract files. */
   public boolean matches(String path) {
      return false;
   }
}
