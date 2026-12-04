package io.github.qa.foundry.application.feature.trafficreception;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.stream.Collectors;

/**
 * Writes everything a candidate example holds, its request and response, so
 * that a scenario can check what a proposed file carries; the APIExamples YAML
 * writer itself is proven by the foundry-infrastructure tests.
 */
public final class CandidatesEchoWriter implements ApiExamplesWriter {
   @Override
   public String write(ApiIdentity api, ExampleSet examples) {
      return api.displayName() + "\n"
            + examples.stream().map(CandidatesEchoWriter::line).collect(Collectors.joining("\n"));
   }

   private static String line(Example example) {
      StringBuilder line = new StringBuilder(example.key().toString()).append(' ');
      example.request().parameters().forEach((name, value) -> line.append(name).append('=').append(value.json()));
      return line.append(' ').append(example.request().body()).append(' ').append(example.response()).toString();
   }
}
