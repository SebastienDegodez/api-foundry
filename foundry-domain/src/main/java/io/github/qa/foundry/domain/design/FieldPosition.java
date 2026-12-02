package io.github.qa.foundry.domain.design;

/**
 * Where a scalar field sits in an operation's request: among its parameters or
 * in its body, at that path.
 */
public record FieldPosition(FieldLocation location, FieldPath path) {
   boolean isInBody() {
      return location == FieldLocation.BODY;
   }

   /** Where the field sits in an example's request. */
   ValuePath valuePath() {
      return isInBody() ? path.inRequestBody() : ValuePath.parameter(path.text());
   }
}
