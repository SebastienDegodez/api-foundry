package io.github.qa.foundry.application.feature.teamspace;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.stream.Collectors;

/**
 * Double of the APIExamples writer that writes every designed example as text,
 * so that two generations compare on what the designer produced. The bytes of
 * the real YAML writer are compared by the foundry-app integration tests.
 */
final class ExamplesEchoWriter implements ApiExamplesWriter {
   @Override
   public String write(ApiIdentity api, ExampleSet examples) {
      return api.displayName() + "\n"
            + examples.stream().map(ExamplesEchoWriter::line).collect(Collectors.joining("\n"));
   }

   private static String line(Example example) {
      return example.key() + " " + example.exchange().request().body() + " " + example.exchange().response();
   }
}
