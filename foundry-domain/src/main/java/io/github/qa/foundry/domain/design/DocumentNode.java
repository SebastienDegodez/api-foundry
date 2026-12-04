package io.github.qa.foundry.domain.design;

/**
 * A node of a document Foundry generates, such as an OpenAPI consolidated from
 * traffic (E2.4): an ordered mapping, a sequence or a scalar. A gateway writes
 * it as text; the domain never sees a parser type.
 */
public sealed interface DocumentNode
      permits DocumentMapping, DocumentSequence, DocumentText, DocumentNumber, DocumentFlag {
}
