package io.github.qa.foundry.domain.shared;

/**
 * A git repository on its forge: on GitHub, exactly {@code owner/name}
 * ({@code payments/order-api}). Shared kernel. Refused with
 * {@link RepositoryLocationInvalid} unless it is exactly as many segments of
 * git names ({@link GitNames}) as its forge names repositories by.
 */
public record RepositoryName(Forge forge, String value) {
   public RepositoryName {
      GitNames.exactly(value, forge.segments());
   }
}
