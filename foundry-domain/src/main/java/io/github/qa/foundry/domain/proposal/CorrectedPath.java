package io.github.qa.foundry.domain.proposal;

/**
 * Where the value a person corrects sits in an item's example
 * ({@code request.body.price}, {@code response.body[0].name}), as the item
 * traces it (E5.1).
 */
public record CorrectedPath(String text) {
   public CorrectedPath {
      if (text == null || text.isBlank()) {
         throw new IllegalArgumentException("A correction names the path of the value it replaces");
      }
   }

   boolean names(ValueProvenance traced) {
      return traced.path().equals(text);
   }
}
