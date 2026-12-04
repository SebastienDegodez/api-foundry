package io.github.qa.foundry.domain.design;

/**
 * The id of a workflow ({@code payer-une-commande}), unique in what one request
 * builds; it names the file {@code arazzo/<id>.arazzo.yaml}.
 */
public record WorkflowId(String value) {
   private static final String FOLDER = "arazzo/";
   private static final String EXTENSION = ".arazzo.yaml";

   public String file() {
      return FOLDER + fileName();
   }

   public String fileName() {
      return value + EXTENSION;
   }
}
