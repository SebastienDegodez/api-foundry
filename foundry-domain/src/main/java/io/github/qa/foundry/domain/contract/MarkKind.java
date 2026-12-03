package io.github.qa.foundry.domain.contract;

/**
 * What a contract writes, outside its operations, that the security rules read
 * (E1.18): a schema that accepts any extra property
 * ({@code additionalProperties: true}), a string without {@code maxLength},
 * {@code enum} nor {@code const} or an array without {@code maxItems}, a server
 * reached over plain {@code http://}, a server without description.
 */
public enum MarkKind {
   OPEN_SCHEMA, UNBOUNDED_SCHEMA, PLAIN_HTTP_SERVER, UNDESCRIBED_SERVER
}
