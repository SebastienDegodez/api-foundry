package io.github.qa.foundry.domain.proposal;

/**
 * What a person writes in place of one value of a review item (E5.1): the path
 * of the value in the example and the new value.
 */
public record Correction(CorrectedPath path, CorrectedValue value) {
   static final String REVIEWER_ORIGIN = "reviewer";

   /** The correction of the value at that path with that JSON text. */
   public Correction(String path, String value) {
      this(new CorrectedPath(path), new CorrectedValue(value));
   }

   /**
    * The value this correction replaces, as its origin becomes the reviewer; any
    * other value as it is.
    */
   ValueProvenance applyTo(ValueProvenance traced) {
      if (!path.names(traced)) {
         return traced;
      }
      return new ValueProvenance(path.text(), value.text(), REVIEWER_ORIGIN);
   }

   /**
    * The reason the journal keeps: the path, the value it replaces and the new one
    * ({@code request.body.price: 0.01 → 0.10}); refused when the item does not
    * trace that path.
    */
   DecisionReason reasonFrom(ItemValues traced) {
      ValueProvenance previous = path.tracedIn(traced);
      return new DecisionReason(path.text() + ": " + previous.value() + " → " + value.text());
   }

   /** This correction as the edit the contract holds it against (E5.5). */
   ValueEdit edit() {
      return new ValueEdit(path, new EditedValue(value.text()));
   }
}
