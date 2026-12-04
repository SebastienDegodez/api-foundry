package io.github.qa.foundry.domain.design;

import java.util.List;

/** The parameters of a step fed by the outputs of earlier steps. */
public record ChainedInputs(List<ChainedInput> inputs) {
   public ChainedInputs {
      inputs = List.copyOf(inputs);
   }
}
