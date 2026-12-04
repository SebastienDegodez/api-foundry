package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.DocumentMapping;

/**
 * Gateway: « Write this generated document as YAML text. » The keys in their
 * order, nothing added nor reordered; the same document gives the same bytes.
 */
public interface GeneratedDocumentWriter {
   String write(DocumentMapping document);
}
