package io.github.qa.foundry.application.design.port;

import java.util.List;

/**
 * Refusal of an Arazzo document Foundry cannot read (E3.8, §11 Données): too
 * large, not UTF-8, not YAML or JSON, not a mapping, too deep, or failing the
 * {@code arazzo-1.1} check. Names the document and its first findings.
 */
public final class ArazzoNotReadable extends RuntimeException {
   private final String document;
   private final List<String> findings;

   public ArazzoNotReadable(String document, List<String> findings) {
      super("ArazzoNotReadable");
      this.document = document;
      this.findings = List.copyOf(findings);
   }

   public String document() {
      return document;
   }

   public List<String> findings() {
      return findings;
   }
}
