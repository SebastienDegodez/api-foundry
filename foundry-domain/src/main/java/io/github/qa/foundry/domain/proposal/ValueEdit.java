package io.github.qa.foundry.domain.proposal;

/**
 * What a person types in place of one value of an item's example while editing
 * it (E5.5): the path of the value and the value typed so far.
 */
public record ValueEdit(CorrectedPath path, EditedValue value) {
   /** The edit of the value at that path, typed as that text. */
   public ValueEdit(String path, String value) {
      this(new CorrectedPath(path), new EditedValue(value));
   }
}
