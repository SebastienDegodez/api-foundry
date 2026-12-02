package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The provenance of a review item: its technique, its algorithm and its traced
 * values (E1.8, E1.12).
 */
class ProvenanceTest {
   @Test
   void anItemWhoseValuesAreNotTracedHasNoValueAndNoNote() {
      Provenance provenance = new Provenance("boundary-values", Optional.of(new AlgorithmRef("boundary.values", 1)));

      assertEquals(List.of(), provenance.values());
      assertEquals(List.of(), provenance.notes());
      assertEquals(ItemValues.none(), new Provenance("nominal").traced());
   }

   @Test
   void keepsTheValuesAndNotesOfTheItemInTheirOrder() {
      ValueProvenance price = new ValueProvenance("response.body.price", "2.5", "contract");
      ItemNote note = new ItemNote("request.body", "NoRequiredField");

      Provenance provenance = new Provenance("nominal", Optional.empty(),
            new ItemValues(List.of(price), List.of(note)));

      assertEquals(List.of(price), provenance.values());
      assertEquals(List.of(note), provenance.notes());
   }
}
