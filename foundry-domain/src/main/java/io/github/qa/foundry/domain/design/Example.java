package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * One example of an operation, produced by a technique (E1.2). Its name is the
 * technique's name: one example per operation and technique.
 */
public record Example(OperationKey operation, Technique technique, ExampleRequest request, ExampleResponse response) {

   /** The example's name within its operation. */
   public String name() {
      return technique.text();
   }
}
