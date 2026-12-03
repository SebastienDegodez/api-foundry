package io.github.qa.foundry.domain.contract;

/**
 * What a contract writes, outside its operations, that the security rules read
 * (E1.18): a schema that accepts any extra property
 * ({@code additionalProperties: true}), a string without {@code maxLength},
 * {@code enum}, {@code const}, {@code format} nor {@code pattern} or an array
 * without {@code maxItems} that a request takes, a server reached over plain
 * {@code http://} beyond the loopback host, a server without description, the
 * place of a name a request takes (a parameter, a property of a request body).
 */
public enum MarkKind {
   OPEN_SCHEMA, UNBOUNDED_SCHEMA, PLAIN_HTTP_SERVER, UNDESCRIBED_SERVER, INPUT_NAME
}
