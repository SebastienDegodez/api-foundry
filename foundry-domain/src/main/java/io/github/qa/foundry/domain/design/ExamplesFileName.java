package io.github.qa.foundry.domain.design;

/**
 * Repository path of an API's examples file,
 * {@code examples/<ApiSlug>.examples.yaml} (PRD §10).
 */
public record ExamplesFileName(ApiSlug slug) {

   public String path() {
      return "examples/" + slug.value() + ".examples.yaml";
   }
}
