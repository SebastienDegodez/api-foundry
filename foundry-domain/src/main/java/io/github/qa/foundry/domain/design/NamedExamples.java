package io.github.qa.foundry.domain.design;

import java.util.List;

/** The named examples of an operation's success response, in contract order. */
public record NamedExamples(List<NamedExample> examples) {
   public NamedExamples {
      examples = List.copyOf(examples);
   }
}
