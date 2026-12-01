package io.github.qa.foundry.application.feature.nominalexamples;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.domain.design.ExampleSet;

/**
 * Double of the APIExamples writer: answers a fixed text. The real YAML writer
 * and the v1alpha1 validity of its file are proven by the foundry-app
 * integration tests.
 */
final class FixedApiExamplesWriter implements ApiExamplesWriter {
   @Override
   public String write(String apiName, String apiVersion, ExampleSet examples) {
      return "APIExamples of " + apiName + " " + apiVersion;
   }
}
