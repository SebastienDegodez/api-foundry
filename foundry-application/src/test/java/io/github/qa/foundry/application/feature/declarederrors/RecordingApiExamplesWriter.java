package io.github.qa.foundry.application.feature.declarederrors;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * Double of the APIExamples writer: keeps the examples it is asked to write, so
 * a scenario reads their requests and responses, and answers a fixed text. The
 * real YAML writer is proven by the foundry-app integration tests.
 */
final class RecordingApiExamplesWriter implements ApiExamplesWriter {
   private ExampleSet written;

   @Override
   public String write(ApiIdentity api, ExampleSet examples) {
      written = examples;
      return "APIExamples of " + api.displayName();
   }

   ExampleSet written() {
      return written;
   }
}
