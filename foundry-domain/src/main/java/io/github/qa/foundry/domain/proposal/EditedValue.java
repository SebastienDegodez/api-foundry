package io.github.qa.foundry.domain.proposal;

/**
 * The value a person types while editing an example, keystroke by keystroke
 * (E5.5), as JSON text ({@code 0.10}, {@code "XL"}; a text that is not JSON is
 * a string). Unlike a {@link CorrectedValue} it may be empty: the person
 * emptied the field.
 */
public record EditedValue(String text) {
   public EditedValue {
      text = text == null ? "" : text;
   }

   /** Whether the person emptied the field: nothing but blanks. */
   public boolean isEmpty() {
      return text.isBlank();
   }
}
