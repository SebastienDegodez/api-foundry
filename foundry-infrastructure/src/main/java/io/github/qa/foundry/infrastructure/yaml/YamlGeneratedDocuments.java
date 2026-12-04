package io.github.qa.foundry.infrastructure.yaml;

import io.github.qa.foundry.application.design.port.GeneratedDocumentWriter;
import io.github.qa.foundry.domain.design.DocumentMapping;

/** Writes a generated document as YAML text. */
public final class YamlGeneratedDocuments implements GeneratedDocumentWriter {
   @Override
   public String write(DocumentMapping document) {
      return "";
   }
}
